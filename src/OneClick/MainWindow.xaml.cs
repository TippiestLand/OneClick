using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using OneClick.Models;
using OneClick.Services;
using OneClick.ViewModels;
using OneClick.Views;

namespace OneClick;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly SettingsService _settingsService;
    private readonly ClickEngine _engine;
    private readonly HotkeyManager _hotkeys = new();
    private readonly TrayService _tray = new();
    private readonly Dictionary<string, UserControl> _pages = new();

    public MainWindow(MainViewModel viewModel, SettingsService settingsService, ClickEngine engine)
    {
        _viewModel = viewModel;
        _settingsService = settingsService;
        _engine = engine;

        InitializeComponent();
        DataContext = viewModel;

        var version = Assembly.GetExecutingAssembly().GetName().Version;
        var caption = "v" + (version is null ? "1.0.0" : version.ToString(3));
        VersionText.Text = caption;
        FooterText.Text = caption + " · TippiestLand";

        viewModel.PositionPicker = PickPosition;
        viewModel.Toast += (title, message) => _tray.Balloon(title, message);

        _tray.Initialize();
        _tray.Show(true);
        _tray.ShowRequested += ShowFromTray;
        _tray.ToggleRequested += () => Dispatcher.BeginInvoke(_viewModel.Toggle);
        _tray.ExitRequested += () => Dispatcher.BeginInvoke(Close);

        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.IsRunning)) _tray.Update(viewModel.IsRunning);
        };
        viewModel.Settings.PropertyChanged += OnSettingsChanged;

        SourceInitialized += OnSourceInitialized;
        StateChanged += OnStateChanged;
        Closing += OnClosing;
        Closed += OnClosed;
        Loaded += OnLoaded;

        ShowPage("clicker");
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Normal)
        {
            BeginAnimation(
                OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                });
        }
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hotkeys.Attach(this);
        _hotkeys.RegistrationFailed += (_, name) => Dispatcher.BeginInvoke(() =>
            _tray.Balloon("OneClick", $"Хоткей «{name}» занят другой программой"));
        RegisterHotkeys();
    }

    private void RegisterHotkeys()
    {
        var settings = _viewModel.Settings;
        _hotkeys.Register("старт/стоп", settings.StartStopHotkey, () => Dispatcher.BeginInvoke(_viewModel.Toggle));
        _hotkeys.Register("аварийный стоп", settings.PanicHotkey, () => Dispatcher.BeginInvoke(_viewModel.StopEngine));
        _hotkeys.Register("выбор точки", settings.PickHotkey, () => Dispatcher.BeginInvoke(() => _viewModel.PickPositionCommand.Execute(null)));
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(AppSettings.StartStopHotkey):
            case nameof(AppSettings.PanicHotkey):
            case nameof(AppSettings.PickHotkey):
                RegisterHotkeys();
                break;
            case nameof(AppSettings.MinimizeToTray) when !_viewModel.Settings.MinimizeToTray:
                _tray.Show(true);
                break;
        }
    }

    private (int X, int Y)? PickPosition()
    {
        var picker = new PositionPickerWindow { Owner = this };
        return picker.ShowDialog() == true ? picker.Selected : null;
    }

    private void ShowPage(string key)
    {
        if (PageHost is null) return;

        if (!_pages.TryGetValue(key, out var page))
        {
            page = key switch
            {
                "settings" => new SettingsView(),
                "themes" => new ThemesView(),
                "hotkeys" => new HotkeysView(),
                "about" => new AboutView(),
                _ => new ClickerView()
            };
            _pages[key] = page;
        }

        if (ReferenceEquals(PageHost.Content, page)) return;

        PageHost.Content = page;
        PageHost.Opacity = 0;
        var translate = new TranslateTransform(0, 14);
        PageHost.RenderTransform = translate;

        PageHost.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(230))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });

        translate.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(280))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string key }) ShowPage(key);
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        if (e.ButtonState != MouseButtonState.Pressed) return;

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // DragMove throws when the button is released before the call.
        }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.Settings.MinimizeToTray)
        {
            HideToTray();
        }
        else
        {
            WindowState = WindowState.Minimized;
        }
    }

    private void Maximize_Click(object sender, RoutedEventArgs e) => ToggleMaximize();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void ThemeToggle_Click(object sender, RoutedEventArgs e) =>
        _viewModel.ToggleThemeCommand.Execute(null);

    private void ToggleMaximize() =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized && _viewModel.Settings.MinimizeToTray)
        {
            HideToTray();
        }
    }

    private void HideToTray()
    {
        Hide();
        _tray.Show(true);
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();

        // Nudge the window above other windows without leaving Topmost enabled.
        var topmost = Topmost;
        Topmost = true;
        Topmost = topmost;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        _engine.Stop("приложение закрыто");
        _settingsService.Save();
        _hotkeys.Dispose();
        _tray.Dispose();
    }

    private void OnClosed(object? sender, EventArgs e) => Application.Current.Shutdown();
}
