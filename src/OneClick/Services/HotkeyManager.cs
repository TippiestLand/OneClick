using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using OneClick.Models;

namespace OneClick.Services;

/// <summary>Registers system-wide hotkeys through RegisterHotKey.</summary>
public sealed class HotkeyManager : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const uint ModNoRepeat = 0x4000;

    private readonly Dictionary<int, (string Name, Action Handler)> _handlers = new();
    private readonly Dictionary<string, int> _ids = new(StringComparer.OrdinalIgnoreCase);

    private HwndSource? _source;
    private IntPtr _window;
    private int _nextId = 0xA100;

    public event EventHandler<string>? RegistrationFailed;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, int key);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr window, int id);

    public void Attach(Window window)
    {
        _window = new WindowInteropHelper(window).Handle;
        _source = HwndSource.FromHwnd(_window);
        _source?.AddHook(WindowProc);
    }

    public bool Register(string name, HotkeyBinding? binding, Action handler)
    {
        Unregister(name);
        if (_window == IntPtr.Zero || binding is null || !binding.IsSet) return false;

        var id = _nextId++;
        var modifiers = binding.Modifiers | ModNoRepeat;
        if (!RegisterHotKey(_window, id, modifiers, binding.VirtualKey))
        {
            RegistrationFailed?.Invoke(this, name);
            return false;
        }

        _handlers[id] = (name, handler);
        _ids[name] = id;
        return true;
    }

    public void Unregister(string name)
    {
        if (!_ids.TryGetValue(name, out var id)) return;
        UnregisterHotKey(_window, id);
        _ids.Remove(name);
        _handlers.Remove(id);
    }

    private IntPtr WindowProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmHotkey && _handlers.TryGetValue(wParam.ToInt32(), out var entry))
        {
            handled = true;
            entry.Handler();
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        foreach (var id in _ids.Values) UnregisterHotKey(_window, id);
        _ids.Clear();
        _handlers.Clear();
        _source?.RemoveHook(WindowProc);
    }
}
