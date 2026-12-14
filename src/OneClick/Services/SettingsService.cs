using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Threading;
using OneClick.Models;

namespace OneClick.Services;

/// <summary>Loads and saves <see cref="AppSettings"/> as JSON under %AppData%\OneClick.</summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _path;
    private DispatcherTimer? _debounce;

    public SettingsService()
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "OneClick");
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "settings.json");
    }

    public string FilePath => _path;

    public AppSettings Settings { get; private set; } = new();

    public void Load()
    {
        try
        {
            if (File.Exists(_path))
            {
                var json = File.ReadAllText(_path);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null) Settings = loaded;
            }
        }
        catch (Exception)
        {
            // A broken file must never prevent the app from starting.
            Settings = new AppSettings();
        }
    }

    /// <summary>Debounced save, safe to call on every property change.</summary>
    public void ScheduleSave()
    {
        _debounce ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _debounce.Tick -= OnDebounceTick;
        _debounce.Tick += OnDebounceTick;
        _debounce.Stop();
        _debounce.Start();
    }

    public void Save()
    {
        _debounce?.Stop();
        try
        {
            var temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(Settings, JsonOptions));
            File.Move(temp, _path, overwrite: true);
        }
        catch (Exception)
        {
            // Ignore disk errors: settings are a convenience, not critical data.
        }
    }

    private void OnDebounceTick(object? sender, EventArgs e)
    {
        _debounce?.Stop();
        Save();
    }
}
