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

    public ToggleSwitch()
    {
        Width = 46;
        Height = 26;
        Cursor = Cursors.Hand;
        Focusable = false;

        Checked += (_, _) => AnimateTo(1);
        Unchecked += (_, _) => AnimateTo(0);
        Loaded += (_, _) =>
        {
            ThumbPosition = IsChecked == true ? 1 : 0;
            InvalidateVisual();
        };

        ThemeService.Instance.Animated += (_, _) => InvalidateVisual();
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

    protected override void OnRender(DrawingContext context)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0 || height <= 0) return;

        var themes = ThemeService.Instance;
        var radius = height / 2;
        var track = new Rect(0, 0, width, height);

        var background = new SolidColorBrush(themes.Get("SurfaceAlt"));
        var border = new Pen(new SolidColorBrush(themes.Get("Stroke")), 1);
        context.DrawRoundedRectangle(background, border, track, radius, radius);

        var accent = themes.Get("Accent");
        var alpha = (byte)Math.Clamp(ThumbPosition * 255, 0, 255);
        var fill = new SolidColorBrush(Color.FromArgb(alpha, accent.R, accent.G, accent.B));
        context.DrawRoundedRectangle(fill, null, track, radius, radius);

        const double padding = 3;
        var diameter = height - padding * 2;
        var left = padding + (width - padding * 2 - diameter) * ThumbPosition;
        var center = new Point(left + diameter / 2, height / 2);

        context.DrawEllipse(
            new SolidColorBrush(Color.FromArgb(45, 0, 0, 0)),
            null,
            new Point(center.X, center.Y + 1.2),
            diameter / 2,
            diameter / 2);

        var thumbColor = Lerp(themes.Get("FgMuted"), themes.Get("OnAccent"), ThumbPosition);
        context.DrawEllipse(new SolidColorBrush(thumbColor), null, center, diameter / 2, diameter / 2);
    }

    private static Color Lerp(Color from, Color to, double t) => Color.FromRgb(
        (byte)(from.R + (to.R - from.R) * t),
        (byte)(from.G + (to.G - from.G) * t),
        (byte)(from.B + (to.B - from.B) * t));
}
