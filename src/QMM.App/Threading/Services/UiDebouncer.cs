using QMM.App.Threading.Abstractions;

namespace QMM.App.Threading.Services;

/// <summary>
/// <see cref="IDebouncer" /> timed by <see cref="TimeProvider" />, running the action through <see cref="IUiDispatcher" />.
/// Every call starts a wait that a later call, <see cref="Flush" /> or <see cref="Cancel" /> cancels, so a superseded
/// wait releases its timer at once. The debouncer disposes each wait's token source itself when the wait ends or is
/// superseded, flushed or cancelled, so it holds nothing for the container to dispose: register it as transient, so
/// every owner (each settings form) gets its own, and call <see cref="Cancel" /> when the owner closes.
/// </summary>
public sealed class UiDebouncer : IDebouncer
{
    private readonly TimeProvider _time;
    private readonly IUiDispatcher _dispatcher;
    private Action? _pending;
    private CancellationTokenSource? _wait;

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
        StopWaiting();
        _pending = action;
        var wait = new CancellationTokenSource();
        _wait = wait;
        _ = Task.Delay(delay, _time, wait.Token).ContinueWith(
            _ => _dispatcher.Post(() => RunIfCurrent(wait)),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnRanToCompletion | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    /// <inheritdoc />
    public void Flush()
    {
        StopWaiting();
        if (_pending is not { } action)
        {
            return;
        }

        _pending = null;
        action();
    }

    /// <inheritdoc />
    public void Cancel()
    {
        StopWaiting();
        _pending = null;
    }

    private void RunIfCurrent(CancellationTokenSource wait)
    {
        if (ReferenceEquals(wait, _wait))
        {
            Flush();
        }
    }

    private void StopWaiting()
    {
        if (_wait is not { } wait)
        {
            return;
        }

        _wait = null;
        wait.Cancel();
        wait.Dispose();
    }
}