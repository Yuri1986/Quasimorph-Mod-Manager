using QMM.App.Threading.Abstractions;

namespace QMM.App.Threading.Services;

/// <summary>
/// <see cref="IDebouncer" /> timed by <see cref="TimeProvider" />, running the action through <see cref="IUiDispatcher" />.
/// Every call starts a short wait that holds nothing to dispose; a wait that a later call, <see cref="Flush" /> or
/// <see cref="Cancel" /> has overtaken does nothing when it ends. Register it as transient, so every owner (each
/// settings form) gets its own.
/// </summary>
public sealed class UiDebouncer : IDebouncer
{
    private readonly TimeProvider _time;
    private readonly IUiDispatcher _dispatcher;
    private Action? _pending;
    private long _generation;

    public UiDebouncer(TimeProvider time, IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(dispatcher);
        _time = time;
        _dispatcher = dispatcher;
    }

    /// <inheritdoc />
    public void Schedule(TimeSpan delay, Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _pending = action;
        var generation = ++_generation;
        _ = Task.Delay(delay, _time).ContinueWith(
            _ => _dispatcher.Post(() => RunIfCurrent(generation)),
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    /// <inheritdoc />
    public bool Flush()
    {
        if (_pending is not { } action)
        {
            return false;
        }

        _pending = null;
        action();
        return true;
    }

    /// <inheritdoc />
    public void Cancel() => _pending = null;

    private void RunIfCurrent(long generation)
    {
        if (generation == _generation)
        {
            Flush();
        }
    }
}