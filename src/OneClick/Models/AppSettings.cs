using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace OneClick.Models;

/// <summary>
/// Everything the application persists between runs.
/// </summary>
public sealed class AppSettings : INotifyPropertyChanged
{
    private ClickMode _mode = ClickMode.Cps;
    private double _cps = 10;
    private int _intervalMs = 100;
    private int _randomPercent = 15;
    private bool _randomize = true;
    private bool _jitterPosition;
    private MouseButtonKind _button = MouseButtonKind.Left;
    private ClickKind _clickType = ClickKind.Single;
    private int _holdMs;
    private PositionMode _position = PositionMode.Cursor;
    private int _fixedX = 960;
    private int _fixedY = 540;
    private int _maxClicks;
    private int _maxSeconds;
    private int _countdownSeconds;
    private bool _playSound;
    private List<SavedPoint> _savedPoints = new();
    private string _themeId = "dark";
    private bool _minimizeToTray = true;
    private bool _startMinimized;
    private bool _topmost;
    private HotkeyBinding _startStop = new() { VirtualKey = 0x75 };   // F6
    private HotkeyBinding _panic = new() { VirtualKey = 0x77 };       // F8
    private HotkeyBinding _pick = new() { VirtualKey = 0x76 };        // F7

    public event PropertyChangedEventHandler? PropertyChanged;

    public ClickMode Mode
    {
        get => _mode;
        set => Set(ref _mode, value);
    }

    /// <summary>Clicks per second (0.1 – 1000).</summary>
    public double Cps
    {
        get => _cps;
        set => Set(ref _cps, Math.Clamp(Math.Round(value, 1), 0.1, 1000));
    }

    /// <summary>Interval between clicks in milliseconds (1 – 600000).</summary>
    public int IntervalMs
    {
        get => _intervalMs;
        set => Set(ref _intervalMs, Math.Clamp(value, 1, 600000));
    }

    public bool Randomize
    {
        get => _randomize;
        set => Set(ref _randomize, value);
    }

    /// <summary>Interval randomization, percent of the base interval (0 – 90).</summary>
    public int RandomPercent
    {
        get => _randomPercent;
        set => Set(ref _randomPercent, Math.Clamp(value, 0, 90));
    }

    /// <summary>Shift the click point by a couple of pixels to look human.</summary>
    public bool JitterPosition
    {
        get => _jitterPosition;
        set => Set(ref _jitterPosition, value);
    }

    public MouseButtonKind Button
    {
        get => _button;
        set => Set(ref _button, value);
    }

    public ClickKind ClickType
    {
        get => _clickType;
        set => Set(ref _clickType, value);
    }

    /// <summary>How long the button is held down, in milliseconds (0 – 500).</summary>
    public int HoldMs
    {
        get => _holdMs;
        set => Set(ref _holdMs, Math.Clamp(value, 0, 500));
    }

    public PositionMode Position
    {
        get => _position;
        set => Set(ref _position, value);
    }

    public int FixedX
    {
        get => _fixedX;
        set => Set(ref _fixedX, value);
    }

    public int FixedY
    {
        get => _fixedY;
        set => Set(ref _fixedY, value);
    }

    /// <summary>Stop after this many clicks, 0 = unlimited.</summary>
    public int MaxClicks
    {
        get => _maxClicks;
        set => Set(ref _maxClicks, Math.Clamp(value, 0, 100_000_000));
    }

    /// <summary>Stop after this many seconds, 0 = unlimited.</summary>
    public int MaxSeconds
    {
        get => _maxSeconds;
        set => Set(ref _maxSeconds, Math.Clamp(value, 0, 31_536_000));
    }

    /// <summary>Countdown before the first click, seconds (0 – 10).</summary>
    public int CountdownSeconds
    {
        get => _countdownSeconds;
        set => Set(ref _countdownSeconds, Math.Clamp(value, 0, 10));
    }

    public bool PlaySound
    {
        get => _playSound;
        set => Set(ref _playSound, value);
    }

    /// <summary>Recently picked click points, newest first.</summary>
    public List<SavedPoint> SavedPoints
    {
        get => _savedPoints;
        set => Set(ref _savedPoints, value ?? new List<SavedPoint>());
    }

    public string ThemeId
    {
        get => _themeId;
        set => Set(ref _themeId, value);
    }

    public bool MinimizeToTray
    {
        get => _minimizeToTray;
        set => Set(ref _minimizeToTray, value);
    }

    public bool StartMinimized
    {
        get => _startMinimized;
        set => Set(ref _startMinimized, value);
    }

    public bool Topmost
    {
        get => _topmost;
        set => Set(ref _topmost, value);
    }

    public HotkeyBinding StartStopHotkey
    {
        get => _startStop;
        set => Set(ref _startStop, value);
    }

    public HotkeyBinding PanicHotkey
    {
        get => _panic;
        set => Set(ref _panic, value);
    }

    public HotkeyBinding PickHotkey
    {
        get => _pick;
        set => Set(ref _pick, value);
    }

    /// <summary>Effective interval in milliseconds for the current mode.</summary>
    [JsonIgnore]
    public double BaseIntervalMs => Mode == ClickMode.Cps
        ? 1000.0 / Math.Max(0.1, Cps)
        : IntervalMs;

    public void NotifyAll()
    {
        foreach (var property in typeof(AppSettings).GetProperties())
        {
            if (property.CanRead) Raise(property.Name);
        }
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        Raise(name);
    }

    private void Raise(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
