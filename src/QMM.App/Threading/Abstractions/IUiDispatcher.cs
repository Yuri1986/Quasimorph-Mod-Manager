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
}