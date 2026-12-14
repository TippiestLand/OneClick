using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using OneClick.Services;

namespace OneClick.Controls;

/// <summary>
/// Circular progress indicator drawn by hand: a soft track, a gradient arc and
/// an indeterminate spinner while the clicker runs without any limit.
///
/// Pens and brushes are created once per palette/thickness change instead of on
/// every frame, which keeps the 60 FPS spinner allocation-free.
/// </summary>
public sealed class ProgressRing : FrameworkElement
{
    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        nameof(Progress),
        typeof(double),
        typeof(ProgressRing),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender, OnProgressChanged));

    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
        nameof(Thickness),
        typeof(double),
        typeof(ProgressRing),
        new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
        nameof(IsActive),
        typeof(bool),
        typeof(ProgressRing),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, OnActiveChanged));

    private readonly DispatcherTimer _spinner;
    private double _angle;

    private Pen? _trackPen;
    private Pen? _glowPen;
    private Pen? _arcPen;
    private Brush? _tipBrush;
    private double _cachedThickness = -1;
    private bool _paletteDirty = true;

    public ProgressRing()
    {
        SnapsToDevicePixels = true;
        _spinner = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _spinner.Tick += (_, _) =>
        {
            if (!IsVisible) return;
            _angle = (_angle + 4.5) % 360;
            InvalidateVisual();
        };

        ThemeService.Instance.Animated += (_, _) =>
        {
            _paletteDirty = true;
            InvalidateVisual();
        };

        Loaded += (_, _) => UpdateSpinner();
        Unloaded += (_, _) => _spinner.Stop();
    }

    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    private static void OnProgressChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ProgressRing)d).UpdateSpinner();

    private static void OnActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ProgressRing)d).UpdateSpinner();

    private void UpdateSpinner()
    {
        if (IsActive && Progress <= 0.001) _spinner.Start();
        else _spinner.Stop();
        InvalidateVisual();
    }

    private void EnsureResources(double thickness)
    {
        if (!_paletteDirty && Math.Abs(_cachedThickness - thickness) < 0.01) return;

        var themes = ThemeService.Instance;
        var stroke = themes.Get("Stroke");
        var accent = themes.Get("Accent");
        var accentAlt = themes.Get("AccentAlt");

        _trackPen = new Pen(new SolidColorBrush(Color.FromArgb(120, stroke.R, stroke.G, stroke.B)), thickness * 0.55)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        ((SolidColorBrush)_trackPen.Brush).Freeze();
        _trackPen.Freeze();

        var gradient = new LinearGradientBrush(accent, accentAlt, new Point(0, 0), new Point(1, 1));
        gradient.Freeze();

        _glowPen = new Pen(new SolidColorBrush(Color.FromArgb(38, accent.R, accent.G, accent.B)), thickness * 2.1)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        ((SolidColorBrush)_glowPen.Brush).Freeze();
        _glowPen.Freeze();

        _arcPen = new Pen(gradient, thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        _arcPen.Freeze();

        var tip = new SolidColorBrush(Colors.White);
        tip.Freeze();
        _tipBrush = tip;

        _cachedThickness = thickness;
        _paletteDirty = false;
    }

    protected override void OnRender(DrawingContext context)
    {
        var size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 4) return;

        var thickness = Math.Clamp(Thickness, 2, size / 4);
        var radius = (size - thickness) / 2 - 1;
        var center = new Point(ActualWidth / 2, ActualHeight / 2);

        EnsureResources(thickness);
        context.DrawEllipse(null, _trackPen, center, radius, radius);

        var progress = Math.Clamp(Progress, 0, 1);
        if (progress <= 0.001 && !IsActive) return;

        var sweep = progress > 0.001 ? Math.Min(359.6, progress * 360) : 92;
        var startAngle = progress > 0.001 ? -90 : _angle;

        var arc = BuildArc(center, radius, startAngle, sweep);
        if (arc is null) return;

        context.DrawGeometry(null, _glowPen, arc);
        context.DrawGeometry(null, _arcPen, arc);

        if (progress > 0.001 && progress < 0.999)
        {
            var end = PointOnCircle(center, radius, startAngle + sweep);
            context.DrawEllipse(_tipBrush, null, end, thickness * 0.28, thickness * 0.28);
        }
    }

    private static StreamGeometry? BuildArc(Point center, double radius, double startAngle, double sweep)
    {
        if (radius <= 0 || sweep <= 0) return null;

        var start = PointOnCircle(center, radius, startAngle);
        var end = PointOnCircle(center, radius, startAngle + sweep);

        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(start, false, false);
            context.ArcTo(
                end,
                new Size(radius, radius),
                0,
                sweep > 180,
                SweepDirection.Clockwise,
                true,
                false);
        }

        geometry.Freeze();
        return geometry;
    }

    private static Point PointOnCircle(Point center, double radius, double angleDegrees)
    {
        var radians = angleDegrees * Math.PI / 180.0;
        return new Point(center.X + radius * Math.Cos(radians), center.Y + radius * Math.Sin(radians));
    }
}
