using System.IO;
using System.Windows;
using System.Windows.Threading;
using OneClick.Services;
using OneClick.ViewModels;

namespace OneClick;

public partial class App : Application
{
    private ClickEngine? _engine;

    public SettingsService SettingsService { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        SettingsService = new SettingsService();
        SettingsService.Load();
        ThemeService.Instance.Initialize(SettingsService.Settings.ThemeId);

        _engine = new ClickEngine();
        var viewModel = new MainViewModel(SettingsService, _engine);
        var window = new MainWindow(viewModel, SettingsService, _engine);

        MainWindow = window;
        window.Show();

        if (SettingsService.Settings.StartMinimized)
        {
            window.WindowState = WindowState.Minimized;
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SettingsService?.Save();
        _engine?.Dispose();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        try
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "OneClick");
            Directory.CreateDirectory(directory);
            File.AppendAllText(
                Path.Combine(directory, "error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {e.Exception}\n\n");
        }
        catch
        {
            // Logging must never mask the original failure.
        }

        MessageBox.Show(
            "Произошла непредвиденная ошибка:\n\n" + e.Exception.Message,
            "OneClick",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
