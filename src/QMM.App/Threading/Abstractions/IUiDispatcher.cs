namespace QMM.App.Threading.Abstractions;

/// <summary>
/// Runs work on the UI thread, so view models can be updated from background threads.
/// </summary>
public interface IUiDispatcher
{
    /// <summary>
    /// Queues <paramref name="action" /> to run on the UI thread, after the work already queued.
    /// </summary>
    void Post(Action action);

    /// <summary>
    /// Runs <paramref name="action" /> on the UI thread and completes with its result: at once when called on the UI
    /// thread, otherwise queued there. Its exception comes back through the returned task.
    /// </summary>
    Task<T> InvokeAsync<T>(Func<Task<T>> action);

    /// <summary>
    /// Runs <paramref name="action" /> on the UI thread and completes when it does: at once when called on the UI
    /// thread, otherwise queued there. Its exception comes back through the returned task.
    /// </summary>
    Task InvokeAsync(Func<Task> action);
}