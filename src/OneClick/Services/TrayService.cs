using System.Drawing;
using System.Windows.Forms;

namespace OneClick.Services;

/// <summary>Keeps a notification-area icon with a small context menu.</summary>
public sealed class TrayService : IDisposable
{
    private NotifyIcon? _icon;

    public event Action? ShowRequested;

    public event Action? ToggleRequested;

    public event Action? ExitRequested;

    public bool IsVisible => _icon?.Visible == true;

    public void Initialize()
    {
        if (_icon is not null) return;

        var menu = new ContextMenuStrip();
        menu.Items.Add("Открыть OneClick", null, (_, _) => ShowRequested?.Invoke());
        menu.Items.Add("Старт / стоп (F6)", null, (_, _) => ToggleRequested?.Invoke());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Выход", null, (_, _) => ExitRequested?.Invoke());

        _icon = new NotifyIcon
        {
            Icon = LoadAppIcon(),
            Text = "OneClick — автокликер",
            ContextMenuStrip = menu,
            Visible = false
        };

        _icon.DoubleClick += (_, _) => ShowRequested?.Invoke();
    }

    public void Show(bool visible)
    {
        if (_icon is not null) _icon.Visible = visible;
    }

    public void Update(bool running)
    {
        if (_icon is null) return;
        _icon.Text = running ? "OneClick — работает (F6)" : "OneClick — готов";
    }

    public void Balloon(string title, string text)
    {
        _icon?.ShowBalloonTip(2500, title, text, ToolTipIcon.Info);
    }

    public void Dispose()
    {
        if (_icon is null) return;
        _icon.Visible = false;
        _icon.Dispose();
        _icon = null;
    }

    private static Icon LoadAppIcon()
    {
        try
        {
            var path = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(path))
            {
                var icon = Icon.ExtractAssociatedIcon(path);
                if (icon is not null) return icon;
            }
        }
        catch
        {
            // Fall back to the stock icon rather than failing at startup.
        }

        return SystemIcons.Application;
    }
}
