using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using OneClick.Services;

namespace OneClick.Controls;

/// <summary>An iOS-style switch that draws itself and animates its thumb.</summary>
public sealed class ToggleSwitch : ToggleButton
{
    public static readonly DependencyProperty ThumbPositionProperty = DependencyProperty.Register(
        nameof(ThumbPosition),
        typeof(double),
        typeof(ToggleSwitch),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private SolidColorBrush? _trackBrush;
    private Pen? _borderPen;
    private SolidColorBrush? _fillBrush;
    private SolidColorBrush? _shadowBrush;
    private SolidColorBrush? _thumbBrush;
    private bool _paletteDirty = true;

    public ToggleSwitch()
    {
        Width = 46;
        Height = 26;
        Cursor = Cursors.Hand;
        Focusable = false;

        // The control paints itself in OnRender; the stock ToggleButton template
        // would otherwise draw its own chrome on top of that drawing.
        Template = null;
        Background = Brushes.Transparent;
        BorderThickness = new Thickness(0);

        Checked += (_, _) => AnimateTo(1);
        Unchecked += (_, _) => AnimateTo(0);
        Loaded += (_, _) =>
        {
            ThumbPosition = IsChecked == true ? 1 : 0;
            InvalidateVisual();
        };

        ThemeService.Instance.Animated += (_, _) =>
        {
            _paletteDirty = true;
            InvalidateVisual();
        };
    }

    public double ThumbPosition
    {
        get => (double)GetValue(ThumbPositionProperty);
        set => SetValue(ThumbPositionProperty, value);
    }

    private void AnimateTo(double target)
    {
        var animation = new DoubleAnimation
        {
            To = target,
            Duration = TimeSpan.FromMilliseconds(190),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };

        BeginAnimation(ThumbPositionProperty, animation);
    }

    private void EnsureResources()
    {
        if (!_paletteDirty && _trackBrush is not null) return;

        var themes = ThemeService.Instance;
        _trackBrush = new SolidColorBrush(themes.Get("SurfaceAlt"));
        _borderPen = new Pen(new SolidColorBrush(themes.Get("Stroke")), 1);
        _fillBrush ??= new SolidColorBrush();
        _shadowBrush ??= new SolidColorBrush(Color.FromArgb(45, 0, 0, 0));
        _thumbBrush ??= new SolidColorBrush();

        _paletteDirty = false;
    }

    protected override void OnRender(DrawingContext context)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0 || height <= 0) return;

        EnsureResources();
        var themes = ThemeService.Instance;
        var radius = height / 2;
        var track = new Rect(0, 0, width, height);

        context.DrawRoundedRectangle(_trackBrush, _borderPen, track, radius, radius);

        var accent = themes.Get("Accent");
        var alpha = (byte)Math.Clamp(ThumbPosition * 255, 0, 255);
        _fillBrush!.Color = Color.FromArgb(alpha, accent.R, accent.G, accent.B);
        context.DrawRoundedRectangle(_fillBrush, null, track, radius, radius);

        const double padding = 3;
        var diameter = height - padding * 2;
        var left = padding + (width - padding * 2 - diameter) * ThumbPosition;
        var center = new Point(left + diameter / 2, height / 2);

        context.DrawEllipse(
            _shadowBrush,
            null,
            new Point(center.X, center.Y + 1.2),
            diameter / 2,
            diameter / 2);

        _thumbBrush!.Color = Lerp(themes.Get("FgMuted"), themes.Get("OnAccent"), ThumbPosition);
        context.DrawEllipse(_thumbBrush, null, center, diameter / 2, diameter / 2);
    }

    private static Color Lerp(Color from, Color to, double t) => Color.FromRgb(
        (byte)(from.R + (to.R - from.R) * t),
        (byte)(from.G + (to.G - from.G) * t),
        (byte)(from.B + (to.B - from.B) * t));
}
