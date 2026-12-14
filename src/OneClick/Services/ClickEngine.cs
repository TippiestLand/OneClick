using System.Diagnostics;
using OneClick.Models;

namespace OneClick.Services;

/// <summary>Immutable snapshot of settings handed to the click loop.</summary>
public sealed class ClickParameters
{
    public ClickMode Mode { get; init; } = ClickMode.Cps;

    public double Cps { get; init; } = 10;

    public int IntervalMs { get; init; } = 100;

    public bool Randomize { get; init; }

    public int RandomPercent { get; init; }

    public bool JitterPosition { get; init; }

    public MouseButtonKind Button { get; init; } = MouseButtonKind.Left;

    public ClickKind ClickType { get; init; } = ClickKind.Single;

    public int HoldMs { get; init; }

    public PositionMode Position { get; init; } = PositionMode.Cursor;

    public int X { get; init; }

    public int Y { get; init; }

    public int MaxClicks { get; init; }

    public int MaxSeconds { get; init; }

    public int CountdownSeconds { get; init; }

    public double BaseIntervalMs => Mode == ClickMode.Cps
        ? 1000.0 / Math.Clamp(Cps, 0.1, 1000)
        : Math.Clamp(IntervalMs, 1, 600000);
}

/// <summary>
/// Generates mouse input on a dedicated high-priority thread so the UI thread
/// never limits the click rate.
/// </summary>
public sealed class ClickEngine : IDisposable
{
    private readonly object _gate = new();
    private readonly Queue<long> _recentClicks = new();

    private Thread? _thread;
    private Stopwatch _clock = new();
    private volatile bool _stop;
    private volatile bool _running;
    private long _clicks;
    private TimeSpan _lastElapsed;
    private ClickParameters? _parameters;

    public event EventHandler<string>? Stopped;

    public event EventHandler<int>? CountdownChanged;

    public bool IsRunning => _running;

    public long Clicks => Interlocked.Read(ref _clicks);

    public TimeSpan Elapsed => _running ? _clock.Elapsed : _lastElapsed;

    /// <summary>Clicks during the last second.</summary>
    public double CurrentCps
    {
        get
        {
            lock (_gate)
            {
                if (!_running) return 0;
                var now = _clock.ElapsedMilliseconds;
                var count = 0;
                foreach (var tick in _recentClicks)
                {
                    if (now - tick <= 1000) count++;
                }

                return count;
            }
        }
    }

    public double AverageCps
    {
        get
        {
            var elapsed = Elapsed.TotalSeconds;
            return elapsed < 0.05 ? 0 : Clicks / elapsed;
        }
    }

    public void Start(ClickParameters parameters)
    {
        if (_running) return;

        _parameters = parameters;
        _clicks = 0;
        _lastElapsed = TimeSpan.Zero;
        lock (_gate) _recentClicks.Clear();
        _clock = Stopwatch.StartNew();
        _stop = false;
        _running = true;

        _thread = new Thread(Loop)
        {
            IsBackground = true,
            Name = "OneClick.Input",
            Priority = ThreadPriority.AboveNormal
        };
        _thread.Start();
    }

    public void Stop(string reason = "остановлено")
    {
        if (!_running && _thread is null) return;
        _stop = true;

        if (_thread is not null && _thread != Thread.CurrentThread)
        {
            // Give the loop a moment to notice the flag; it stops within one interval.
            _thread.Join(500);
        }

        _thread = null;
    }

    public void Toggle(ClickParameters parameters)
    {
        if (_running) Stop();
        else Start(parameters);
    }

    private void Loop()
    {
        var parameters = _parameters!;
        var random = new Random();
        var reason = "остановлено";

        NativeInput.timeBeginPeriod(1);
        try
        {
            if (parameters.CountdownSeconds > 0)
            {
                for (var second = parameters.CountdownSeconds; second > 0 && !_stop; second--)
                {
                    CountdownChanged?.Invoke(this, second);
                    for (var slice = 0; slice < 10 && !_stop; slice++) Thread.Sleep(100);
                }

                if (!_stop) CountdownChanged?.Invoke(this, 0);
            }

            double nextAt = 0;
            while (!_stop)
            {
                WaitUntil(nextAt);
                if (_stop) break;

                PerformClick(parameters, random);
                Interlocked.Increment(ref _clicks);
                TrackClick();

                if (parameters.MaxClicks > 0 && Clicks >= parameters.MaxClicks)
                {
                    reason = "лимит кликов";
                    break;
                }

                if (parameters.MaxSeconds > 0 && _clock.Elapsed.TotalSeconds >= parameters.MaxSeconds)
                {
                    reason = "лимит времени";
                    break;
                }

                nextAt += NextInterval(parameters, random);
            }
        }
        catch (Exception exception)
        {
            reason = "ошибка: " + exception.Message;
        }
        finally
        {
            NativeInput.timeEndPeriod(1);
            _clock.Stop();
            _lastElapsed = _clock.Elapsed;
            _running = false;
            _stop = true;
            CountdownChanged?.Invoke(this, 0);
            Stopped?.Invoke(this, reason);
        }
    }

    private void WaitUntil(double targetMilliseconds)
    {
        while (!_stop)
        {
            var remaining = targetMilliseconds - _clock.Elapsed.TotalMilliseconds;
            if (remaining <= 0.2) return;

            if (remaining > 2.5)
            {
                // Sleep in short slices: this avoids thousands of 1 ms wake-ups per
                // click while still letting the stop flag win within ~10 ms.
                Thread.Sleep((int)Math.Min(remaining - 1.5, 10));
            }
            else
            {
                Thread.SpinWait(120);
            }
        }
    }

    private static double NextInterval(ClickParameters parameters, Random random)
    {
        var interval = parameters.BaseIntervalMs;
        if (parameters.Randomize && parameters.RandomPercent > 0)
        {
            var factor = 1 + ((random.NextDouble() * 2 - 1) * (parameters.RandomPercent / 100.0));
            interval = Math.Max(1, interval * factor);
        }

        return interval;
    }

    private static void PerformClick(ClickParameters parameters, Random random)
    {
        if (parameters.Position == PositionMode.Fixed)
        {
            var x = parameters.X;
            var y = parameters.Y;
            if (parameters.JitterPosition)
            {
                x += random.Next(-2, 3);
                y += random.Next(-2, 3);
            }

            NativeInput.SetCursorPos(x, y);
        }

        var (down, up) = parameters.Button switch
        {
            MouseButtonKind.Right => (NativeInput.RightDown, NativeInput.RightUp),
            MouseButtonKind.Middle => (NativeInput.MiddleDown, NativeInput.MiddleUp),
            _ => (NativeInput.LeftDown, NativeInput.LeftUp)
        };

        var repeats = parameters.ClickType == ClickKind.Double ? 2 : 1;
        for (var index = 0; index < repeats; index++)
        {
            if (index > 0) Thread.Sleep(35);
            NativeInput.Send(down);
            if (parameters.HoldMs > 0) Thread.Sleep(parameters.HoldMs);
            NativeInput.Send(up);
        }
    }

    private void TrackClick()
    {
        lock (_gate)
        {
            var now = _clock.ElapsedMilliseconds;
            _recentClicks.Enqueue(now);
            while (_recentClicks.Count > 0 && now - _recentClicks.Peek() > 1100)
            {
                _recentClicks.Dequeue();
            }
        }
    }

    public void Dispose()
    {
        Stop();
        _stop = true;
    }
}
