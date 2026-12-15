using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace OneClick.Infrastructure;

/// <summary>Animates mouse-wheel scrolling instead of jumping by fixed lines.</summary>
public static class SmoothScroll
{
    private const double PixelsPerNotch = 110;
    private const double DurationSeconds = 0.24;

    private static readonly ConditionalWeakTable<ScrollViewer, ScrollAnimation> Animations = new();

    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled",
        typeof(bool),
        typeof(SmoothScroll),
        new PropertyMetadata(false, OnIsEnabledChanged));

    public static void SetIsEnabled(DependencyObject element, bool value) =>
        element.SetValue(IsEnabledProperty, value);

    public static bool GetIsEnabled(DependencyObject element) =>
        (bool)element.GetValue(IsEnabledProperty);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ScrollViewer viewer) return;

        if ((bool)e.NewValue)
        {
            viewer.PreviewMouseWheel += OnPreviewMouseWheel;
            viewer.Unloaded += OnUnloaded;
        }
        else
        {
            viewer.PreviewMouseWheel -= OnPreviewMouseWheel;
            viewer.Unloaded -= OnUnloaded;
            Stop(viewer);
        }
    }

    private static void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ScrollViewer viewer || viewer.ScrollableHeight <= 0) return;

        e.Handled = true;
        if (e.Delta == 0) return;

        var state = Animations.GetOrCreateValue(viewer);
        var current = viewer.VerticalOffset;
        var baseTarget = state.Timer?.IsEnabled == true ? state.Target : current;
        var target = Math.Clamp(
            baseTarget - e.Delta / 120.0 * PixelsPerNotch,
            0,
            viewer.ScrollableHeight);

        state.From = current;
        state.Target = target;
        state.Started = Stopwatch.GetTimestamp();

        if (state.Timer is null)
        {
            state.Timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
            state.Timer.Tick += (_, _) => Animate(viewer);
        }

        if (!state.Timer.IsEnabled) state.Timer.Start();
    }

    private static void Animate(ScrollViewer viewer)
    {
        var state = Animations.GetOrCreateValue(viewer);
        if (state.Timer is null) return;

        var elapsed = (Stopwatch.GetTimestamp() - state.Started) / (double)Stopwatch.Frequency;
        var progress = Math.Clamp(elapsed / DurationSeconds, 0, 1);

        if (progress >= 1)
        {
            viewer.ScrollToVerticalOffset(state.Target);
            state.Timer.Stop();
            return;
        }

        // Cubic ease-out: quick start, soft landing.
        var eased = 1 - Math.Pow(1 - progress, 3);
        viewer.ScrollToVerticalOffset(state.From + (state.Target - state.From) * eased);
    }

    private static void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is not ScrollViewer viewer) return;
        viewer.PreviewMouseWheel -= OnPreviewMouseWheel;
        viewer.Unloaded -= OnUnloaded;
        Stop(viewer);
    }

    private static void Stop(ScrollViewer viewer)
    {
        if (Animations.TryGetValue(viewer, out var state))
        {
            state.Timer?.Stop();
            Animations.Remove(viewer);
        }
    }

    private sealed class ScrollAnimation
    {
        public double From;
        public double Target;
        public long Started;
        public DispatcherTimer? Timer;
    }
}
