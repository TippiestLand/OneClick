using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using OneClick.Models;

namespace OneClick.Services;

/// <summary>
/// Owns every theme brush in the application and animates a smooth color transition
/// when the palette changes.
///
/// WPF freezes Freezables that end up inside sealed templates, so a frozen brush
/// cannot be mutated. Instead of relying on mutation alone, the service keeps a
/// mutable copy for custom-drawn controls and swaps the resource brush whenever the
/// existing one has been frozen.
/// </summary>
public sealed class ThemeService
{
    public static ThemeService Instance { get; } = new();

    private static readonly string[] PaletteKeys =
    [
        "Bg", "BgAlt", "Surface", "SurfaceAlt", "Stroke", "Fg", "FgMuted",
        "Accent", "AccentAlt", "OnAccent", "AccentSoft", "Danger", "Success", "Warning"
    ];

    private readonly Dictionary<string, SolidColorBrush> _brushes = new();
    private readonly Dictionary<string, Color> _colors = new();
    private DispatcherTimer? _animation;
    private Dictionary<string, Color>? _from;
    private Dictionary<string, Color>? _to;
    private DateTime _animationStart;
    private bool _initialized;

    public IReadOnlyList<ThemeDefinition> Themes { get; } =
    [
        new() { Id = "dark", Name = "Тёмная", IsDark = true, Bg = "#0A0C10", BgAlt = "#12151D", Surface = "#141821", SurfaceAlt = "#1B202B", Stroke = "#262C39", Fg = "#EAF0FF", FgMuted = "#8B94A7", Accent = "#6C8CFF", AccentAlt = "#9B6CFF" },
        new() { Id = "light", Name = "Светлая", IsDark = false, Bg = "#F4F6FB", BgAlt = "#E7ECF6", Surface = "#FFFFFF", SurfaceAlt = "#F0F3FA", Stroke = "#DDE3EF", Fg = "#121722", FgMuted = "#667085", Accent = "#3B6BFF", AccentAlt = "#7C4DFF" },
        new() { Id = "midnight", Name = "Полночь", IsDark = true, Bg = "#060A18", BgAlt = "#0B1330", Surface = "#0E1730", SurfaceAlt = "#14203D", Stroke = "#1F2E52", Fg = "#E6EDFF", FgMuted = "#7E8CB3", Accent = "#4DA3FF", AccentAlt = "#6C7BFF" },
        new() { Id = "ocean", Name = "Океан", IsDark = true, Bg = "#04141A", BgAlt = "#062028", Surface = "#08232B", SurfaceAlt = "#0C2F39", Stroke = "#12414E", Fg = "#E3FBFF", FgMuted = "#7BAAB5", Accent = "#22C1C3", AccentAlt = "#2E86DE" },
        new() { Id = "forest", Name = "Лес", IsDark = true, Bg = "#07130D", BgAlt = "#0A1D14", Surface = "#0C2118", SurfaceAlt = "#103026", Stroke = "#174535", Fg = "#E6FFF2", FgMuted = "#7FAE97", Accent = "#3DDC84", AccentAlt = "#7BE495" },
        new() { Id = "neon", Name = "Неон", IsDark = true, Bg = "#0E0018", BgAlt = "#18012B", Surface = "#1E0133", SurfaceAlt = "#290144", Stroke = "#3C0A63", Fg = "#FBEFFF", FgMuted = "#B48ACC", Accent = "#C04CFF", AccentAlt = "#FF4ECD" },
        new() { Id = "sunset", Name = "Закат", IsDark = true, Bg = "#160709", BgAlt = "#250B11", Surface = "#2B0E14", SurfaceAlt = "#38121A", Stroke = "#4E1A25", Fg = "#FFEDEF", FgMuted = "#C08A92", Accent = "#FF6B6B", AccentAlt = "#FFA94D" },
        new() { Id = "amber", Name = "Янтарь", IsDark = true, Bg = "#120E05", BgAlt = "#1D1608", Surface = "#221A0A", SurfaceAlt = "#2E2410", Stroke = "#453515", Fg = "#FFF6E0", FgMuted = "#C2AE7E", Accent = "#FFB020", AccentAlt = "#FFD166" },
        new() { Id = "rose", Name = "Розовая", IsDark = false, Bg = "#FFF5F8", BgAlt = "#FFE7EF", Surface = "#FFFFFF", SurfaceAlt = "#FFF0F5", Stroke = "#F6D6E3", Fg = "#221019", FgMuted = "#8A6B78", Accent = "#FF4D8D", AccentAlt = "#FF8AB3" },
        new() { Id = "slate", Name = "Графит", IsDark = false, Bg = "#EFF1F5", BgAlt = "#E1E5EE", Surface = "#FFFFFF", SurfaceAlt = "#F5F7FA", Stroke = "#D3D9E4", Fg = "#11151C", FgMuted = "#5C6675", Accent = "#1F2937", AccentAlt = "#4B5563" }
    ];

    public ThemeDefinition Current { get; private set; } = null!;

    public event EventHandler? Changed;

    /// <summary>Raised on every animation frame so custom-drawn controls can repaint.</summary>
    public event EventHandler? Animated;

    public void Initialize(string themeId)
    {
        if (_initialized) return;
        _initialized = true;

        foreach (var key in PaletteKeys)
        {
            var brush = new SolidColorBrush(Colors.Transparent);
            _brushes[key] = brush;
            _colors[key] = Colors.Transparent;
            Application.Current.Resources[key] = brush;
        }

        UpdateBackground();
        Apply(Find(themeId), animate: false);
    }

    public ThemeDefinition Find(string id) =>
        Themes.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) ?? Themes[0];

    public Color Get(string key) => _colors.TryGetValue(key, out var color) ? color : Colors.Transparent;

    public bool IsDark => Current.IsDark;

    /// <summary>Switch palette. When <paramref name="animate"/> is true the colors cross-fade.</summary>
    public void Apply(string id, bool animate = true) => Apply(Find(id), animate);

    public void Apply(ThemeDefinition theme, bool animate = true)
    {
        if (!_initialized) throw new InvalidOperationException("Call Initialize first.");

        var target = BuildPalette(theme);
        if (!animate || Current is null)
        {
            Write(target);
            Current = theme;
            Animated?.Invoke(this, EventArgs.Empty);
            Changed?.Invoke(this, EventArgs.Empty);
            return;
        }

        _from = ReadCurrent();
        _to = target;
        _animationStart = DateTime.UtcNow;

        _animation ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _animation.Tick -= OnAnimationTick;
        _animation.Tick += OnAnimationTick;
        _animation.Start();

        Current = theme;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        const double duration = 340;
        var progress = Math.Clamp((DateTime.UtcNow - _animationStart).TotalMilliseconds / duration, 0, 1);
        var eased = 1 - Math.Pow(1 - progress, 3);

        if (_from is not null && _to is not null)
        {
            foreach (var key in PaletteKeys)
            {
                if (_from.TryGetValue(key, out var start) && _to.TryGetValue(key, out var end))
                {
                    SetColor(key, Lerp(start, end, eased));
                }
            }

            UpdateBackground();
        }

        Animated?.Invoke(this, EventArgs.Empty);

        if (progress >= 1)
        {
            _animation?.Stop();
            _from = null;
            _to = null;
        }
    }

    private void Write(Dictionary<string, Color> palette)
    {
        foreach (var (key, color) in palette) SetColor(key, color);
        UpdateBackground();
    }

    private void SetColor(string key, Color color)
    {
        _colors[key] = color;

        // A brush that has been frozen by WPF cannot be changed, so swap in a new one.
        if (_brushes.TryGetValue(key, out var brush) && !brush.IsFrozen)
        {
            brush.Color = color;
            return;
        }

        var fresh = new SolidColorBrush(color);
        _brushes[key] = fresh;
        Application.Current.Resources[key] = fresh;
    }

    private void UpdateBackground()
    {
        var gradient = new LinearGradientBrush(
            _colors["Bg"],
            _colors["BgAlt"],
            new Point(0, 0),
            new Point(1, 1));

        Application.Current.Resources["BgGradient"] = gradient;
    }

    private Dictionary<string, Color> ReadCurrent()
    {
        var result = new Dictionary<string, Color>(PaletteKeys.Length);
        foreach (var key in PaletteKeys) result[key] = Get(key);
        return result;
    }

    private Dictionary<string, Color> BuildPalette(ThemeDefinition theme)
    {
        var accent = Parse(theme.Accent);
        var surface = Parse(theme.Surface);

        return new Dictionary<string, Color>(PaletteKeys.Length)
        {
            ["Bg"] = Parse(theme.Bg),
            ["BgAlt"] = Parse(theme.BgAlt),
            ["Surface"] = surface,
            ["SurfaceAlt"] = Parse(theme.SurfaceAlt),
            ["Stroke"] = Parse(theme.Stroke),
            ["Fg"] = Parse(theme.Fg),
            ["FgMuted"] = Parse(theme.FgMuted),
            ["Accent"] = accent,
            ["AccentAlt"] = Parse(theme.AccentAlt),
            ["OnAccent"] = Parse(theme.OnAccent),
            ["AccentSoft"] = Blend(accent, surface, 0.14),
            ["Danger"] = Parse(theme.IsDark ? "#FF5C7A" : "#E5484D"),
            ["Success"] = Parse(theme.IsDark ? "#3DDC84" : "#17A673"),
            ["Warning"] = Parse(theme.IsDark ? "#FFB020" : "#D98300")
        };
    }

    public static Color Parse(string hex)
    {
        try
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }
        catch
        {
            return Colors.Magenta;
        }
    }

    private static Color Lerp(Color from, Color to, double t) => Color.FromArgb(
        (byte)(from.A + (to.A - from.A) * t),
        (byte)(from.R + (to.R - from.R) * t),
        (byte)(from.G + (to.G - from.G) * t),
        (byte)(from.B + (to.B - from.B) * t));

    private static Color Blend(Color top, Color bottom, double amount) => Color.FromRgb(
        (byte)(bottom.R + (top.R - bottom.R) * amount),
        (byte)(bottom.G + (top.G - bottom.G) * amount),
        (byte)(bottom.B + (top.B - bottom.B) * amount));
}
