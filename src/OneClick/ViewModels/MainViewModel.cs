using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using OneClick.Infrastructure;
using OneClick.Models;
using OneClick.Services;

namespace OneClick.ViewModels;

/// <summary>A one-click speed preset shown as a chip on the main page.</summary>
public sealed record Preset(string Name, string Hint, double Cps, MouseButtonKind Button, bool Randomize);

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly SettingsService _settingsService;
    private readonly ClickEngine _engine;
    private readonly DispatcherTimer _uiTimer;

    private bool _isRunning;
    private int _countdown;
    private double _progress;
    private long _clicks;
    private string _elapsedText = "00:00";
    private string _cpsText = "0.0";
    private string _averageText = "0.0";

    public MainViewModel(SettingsService settingsService, ClickEngine engine)
    {
        _settingsService = settingsService;
        _engine = engine;
        Settings = settingsService.Settings;
        CurrentTheme = ThemeService.Instance.Find(Settings.ThemeId);
        ThemeItems = new ObservableCollection<ThemeItem>(
            ThemeService.Instance.Themes.Select(theme => new ThemeItem(theme, theme.Id == CurrentTheme.Id)));
        ToggleCommand = new RelayCommand(Toggle);
        ApplyThemeCommand = new RelayCommand(parameter =>
        {
            var id = parameter as string ?? (parameter as ThemeDefinition)?.Id;
            if (id is not null) ApplyTheme(id);
        });
        ToggleThemeCommand = new RelayCommand(() =>
            ApplyTheme(ThemeService.Instance.Current.IsDark ? "light" : "dark"));
        ApplyPresetCommand = new RelayCommand(parameter =>
        {
            if (parameter is Preset preset) ApplyPreset(preset);
        });
        PickPositionCommand = new RelayCommand(PickPosition);
        SetModeCommand = new RelayCommand(parameter =>
        {
            if (parameter is string mode && Enum.TryParse<ClickMode>(mode, true, out var parsed))
            {
                Settings.Mode = parsed;
            }
        });

        _engine.Stopped += OnEngineStopped;
        _engine.CountdownChanged += OnCountdownChanged;
        Settings.PropertyChanged += OnSettingsChanged;

        _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        _uiTimer.Tick += (_, _) => RefreshStats();
        _uiTimer.Start();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised when the window should show a tray balloon.</summary>
    public event Action<string, string>? Toast;

    public AppSettings Settings { get; }

    public ObservableCollection<ThemeItem> ThemeItems { get; }

    public ThemeDefinition CurrentTheme { get; private set; }

    public IReadOnlyList<Preset> Presets { get; } =
    [
        new("Обычный", "10 CPS", 10, MouseButtonKind.Left, true),
        new("Турбо", "100 CPS", 100, MouseButtonKind.Left, false),
        new("Снайпер", "0.5 CPS", 0.5, MouseButtonKind.Left, true),
        new("Ферма", "8 CPS", 8, MouseButtonKind.Left, true),
        new("Idle", "1 CPS", 1, MouseButtonKind.Left, false)
    ];

    public ICommand ToggleCommand { get; }

    public ICommand ApplyThemeCommand { get; }

    public ICommand ToggleThemeCommand { get; }

    public ICommand ApplyPresetCommand { get; }

    public ICommand PickPositionCommand { get; }

    public ICommand SetModeCommand { get; }

    /// <summary>Set by the main window: shows the full-screen position picker.</summary>
    public Func<(int X, int Y)?>? PositionPicker { get; set; }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (_isRunning == value) return;
            _isRunning = value;
            Raise(nameof(IsRunning));
            Raise(nameof(StartButtonText));
            Raise(nameof(StatusText));
            Raise(nameof(StatusBrushKey));
        }
    }

    public int Countdown
    {
        get => _countdown;
        private set
        {
            if (_countdown == value) return;
            _countdown = value;
            Raise(nameof(Countdown));
            Raise(nameof(IsCountingDown));
            Raise(nameof(StatusText));
            Raise(nameof(StartButtonText));
        }
    }

    public bool IsCountingDown => _countdown > 0;

    public string StartButtonText => IsRunning ? "СТОП" : IsCountingDown ? _countdown.ToString() : "СТАРТ";

    public string StatusText => IsRunning
        ? IsCountingDown ? $"Отсчёт: {_countdown}" : "Работает"
        : "Готов";

    public string StatusBrushKey => IsRunning ? "Success" : "FgMuted";

    public string HotkeyHint => Settings.StartStopHotkey.IsSet
        ? $"Хоткей: {Settings.StartStopHotkey.Display}"
        : "Хоткей не назначен";

    public string ClicksText => _clicks.ToString("N0");

    public string ElapsedText => _elapsedText;

    public string CpsText => _cpsText;

    public string AverageText => _averageText;

    public bool IsDoubleClick
    {
        get => Settings.ClickType == ClickKind.Double;
        set
        {
            Settings.ClickType = value ? ClickKind.Double : ClickKind.Single;
            Raise(nameof(IsDoubleClick));
        }
    }

    public double Progress
    {
        get => _progress;
        private set
        {
            if (Math.Abs(_progress - value) < 0.0005) return;
            _progress = value;
            Raise(nameof(Progress));
        }
    }

    public bool IsDarkTheme => ThemeService.Instance.Current.IsDark;

    public string ThemeIcon => IsDarkTheme ? "\uE706" : "\uE708";

    public string PositionSummary => Settings.Position == PositionMode.Fixed
        ? $"{Settings.FixedX} × {Settings.FixedY}"
        : "За курсором";

    public string CpsSummary => Settings.Mode == ClickMode.Cps
        ? $"{Settings.Cps:0.#} CPS"
        : $"{Settings.IntervalMs} мс";

    public void Toggle()
    {
        if (_engine.IsRunning)
        {
            _engine.Stop();
            return;
        }

        _engine.Start(BuildParameters());
        IsRunning = true;
        Countdown = Settings.CountdownSeconds;
    }

    public void StopEngine()
    {
        if (_engine.IsRunning) _engine.Stop("остановлено пользователем");
    }

    public void ApplyTheme(string id)
    {
        Settings.ThemeId = id;
        ThemeService.Instance.Apply(id);
        CurrentTheme = ThemeService.Instance.Find(id);
        foreach (var item in ThemeItems)
        {
            item.IsSelected = item.Definition.Id == CurrentTheme.Id;
        }

        Raise(nameof(CurrentTheme));
        Raise(nameof(IsDarkTheme));
        Raise(nameof(ThemeIcon));
    }

    public void ApplyPreset(Preset preset)
    {
        Settings.Mode = ClickMode.Cps;
        Settings.Cps = preset.Cps;
        Settings.Button = preset.Button;
        Settings.Randomize = preset.Randomize;
        Settings.RandomPercent = preset.Randomize ? 12 : 0;
        Raise(nameof(CpsSummary));
    }

    private void PickPosition()
    {
        if (PositionPicker is null) return;
        var point = PositionPicker();
        if (point is null) return;

        Settings.FixedX = point.Value.X;
        Settings.FixedY = point.Value.Y;
        Settings.Position = PositionMode.Fixed;
        Raise(nameof(PositionSummary));
    }

    private ClickParameters BuildParameters() => new()
    {
        Mode = Settings.Mode,
        Cps = Settings.Cps,
        IntervalMs = Settings.IntervalMs,
        Randomize = Settings.Randomize,
        RandomPercent = Settings.RandomPercent,
        JitterPosition = Settings.JitterPosition,
        Button = Settings.Button,
        ClickType = Settings.ClickType,
        HoldMs = Settings.HoldMs,
        Position = Settings.Position,
        X = Settings.FixedX,
        Y = Settings.FixedY,
        MaxClicks = Settings.MaxClicks,
        MaxSeconds = Settings.MaxSeconds,
        CountdownSeconds = Settings.CountdownSeconds
    };

    private void OnEngineStopped(object? sender, string reason)
    {
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            IsRunning = false;
            Countdown = 0;
            RefreshStats();
            if (Settings.PlaySound) System.Media.SystemSounds.Asterisk.Play();
            Toast?.Invoke("OneClick", reason switch
            {
                "лимит кликов" => $"Готово: {ClicksText} кликов",
                "лимит времени" => "Готово: время вышло",
                "остановлено" => "Остановлено",
                _ => reason
            });
        });
    }

    private void OnCountdownChanged(object? sender, int seconds)
    {
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            Countdown = seconds;
            if (seconds > 0) IsRunning = true;
        });
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        _settingsService.ScheduleSave();

        switch (e.PropertyName)
        {
            case nameof(AppSettings.StartStopHotkey):
            case nameof(AppSettings.PanicHotkey):
            case nameof(AppSettings.PickHotkey):
                Raise(nameof(HotkeyHint));
                break;
            case nameof(AppSettings.Mode):
                Raise(nameof(CpsSummary));
                break;
            case nameof(AppSettings.Cps):
            case nameof(AppSettings.IntervalMs):
                Raise(nameof(CpsSummary));
                break;
            case nameof(AppSettings.Position):
            case nameof(AppSettings.FixedX):
            case nameof(AppSettings.FixedY):
                Raise(nameof(PositionSummary));
                break;
            case nameof(AppSettings.ClickType):
                Raise(nameof(IsDoubleClick));
                break;
        }
    }

    private void RefreshStats()
    {
        var clicks = _engine.Clicks;
        if (_clicks != clicks)
        {
            _clicks = clicks;
            Raise(nameof(ClicksText));
        }

        var elapsed = FormatTime(_engine.Elapsed);
        if (_elapsedText != elapsed)
        {
            _elapsedText = elapsed;
            Raise(nameof(ElapsedText));
        }

        var cps = _engine.IsRunning ? _engine.CurrentCps : 0;
        var cpsText = cps.ToString("0.0");
        if (_cpsText != cpsText)
        {
            _cpsText = cpsText;
            Raise(nameof(CpsText));
        }

        var average = _engine.AverageCps.ToString("0.0");
        if (_averageText != average)
        {
            _averageText = average;
            Raise(nameof(AverageText));
        }

        if (Settings.MaxClicks > 0)
        {
            Progress = Math.Clamp((double)_engine.Clicks / Settings.MaxClicks, 0, 1);
        }
        else if (Settings.MaxSeconds > 0)
        {
            Progress = Math.Clamp(_engine.Elapsed.TotalSeconds / Settings.MaxSeconds, 0, 1);
        }
        else
        {
            Progress = 0;
        }
    }

    private static string FormatTime(TimeSpan time) =>
        time.TotalHours >= 1
            ? time.ToString(@"h\:mm\:ss")
            : time.ToString(@"mm\:ss");

    private void Raise(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
