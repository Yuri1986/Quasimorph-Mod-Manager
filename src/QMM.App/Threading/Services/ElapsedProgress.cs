using System.Globalization;

using QMM.App.Threading.Abstractions;

namespace QMM.App.Threading.Services;

/// <summary>
/// Passes each step on with the time since the work started ("Starting SteamCMD · 0:42"), and passes the last step on
/// again every second, so a step that takes minutes (SteamCMD prints nothing for long stretches) still shows that the
/// work goes on. An empty step is passed on as it is, without a time (it clears the text). Nothing is passed on after
/// <see cref="Dispose" />. Created by <see cref="IElapsedProgressFactory" />; the owner disposes it.
/// </summary>
public sealed class ElapsedProgress : IElapsedProgress
{
    /// <summary>
    /// How often the time is passed on again.
    /// </summary>
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private readonly IProgress<string> _inner;
    private readonly TimeProvider _time;
    private readonly long _started;
    private readonly ITimer _timer;
    private readonly Lock _lock = new();
    private string? _step;
    private bool _disposed;

    /// <summary>
    /// Starts the clock now.
    /// </summary>
    /// <param name="inner">Receives the steps with the time.</param>
    /// <param name="time">The clock and the timer.</param>
    public ElapsedProgress(IProgress<string> inner, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(time);
        _inner = inner;
        _time = time;
        _started = time.GetTimestamp();
        _timer = time.CreateTimer(_ => Tick(), null, Interval, Interval);
    }

    /// <inheritdoc />
    public void Report(string value)
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            _step = value;
            _inner.Report(Compose());
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_lock)
        {
            _disposed = true;
        }

        _timer.Dispose();
    }

    private void Tick()
    {
        lock (_lock)
        {
            if (!_disposed && !string.IsNullOrEmpty(_step))
            {
                _inner.Report(Compose());
            }
        }
    }

    // "<step> · m:ss"; minutes keep counting past an hour.
    private string Compose()
    {
        if (string.IsNullOrEmpty(_step))
        {
            return _step ?? string.Empty;
        }

        var elapsed = _time.GetElapsedTime(_started);
        return string.Create(CultureInfo.InvariantCulture, $"{_step} · {(int)elapsed.TotalMinutes}:{elapsed.Seconds:00}");
    }
}