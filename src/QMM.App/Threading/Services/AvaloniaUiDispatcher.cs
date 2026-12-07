using Avalonia.Threading;

using QMM.App.Threading.Abstractions;

namespace QMM.App.Threading.Services;

/// <summary>
/// <see cref="IUiDispatcher" /> on Avalonia's UI thread dispatcher.
/// </summary>
public sealed class AvaloniaUiDispatcher : IUiDispatcher
{
    /// <inheritdoc />
    public void Post(Action action) => Dispatcher.UIThread.Post(action);

    /// <inheritdoc />
    public void PostBackground(Action action) => Dispatcher.UIThread.Post(action, DispatcherPriority.Background);

    /// <inheritdoc />
    public Task<T> InvokeAsync<T>(Func<Task<T>> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return Dispatcher.UIThread.CheckAccess() ? RunInline(action) : Dispatcher.UIThread.InvokeAsync(action);
    }

    /// <inheritdoc />
    public Task InvokeAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return Dispatcher.UIThread.CheckAccess() ? RunInline(action) : Dispatcher.UIThread.InvokeAsync(action);
    }

    // A synchronous throw faults the returned task, as it does when the work is queued.
    private static Task<T> RunInline<T>(Func<Task<T>> action)
    {
        try
        {
            return action();
        }
        catch (Exception exception)
        {
            return Task.FromException<T>(exception);
        }
    }

    private static Task RunInline(Func<Task> action)
    {
        try
        {
            return action();
        }
        catch (Exception exception)
        {
            return Task.FromException(exception);
        }
    }
}