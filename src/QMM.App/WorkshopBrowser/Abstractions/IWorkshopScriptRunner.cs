namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// Runs the Workshop browser's work that its callers can't await: scripts in a page that may already be gone, and the
/// work that page events start. A failure is logged here and never reaches the caller's event.
/// </summary>
public interface IWorkshopScriptRunner
{
    /// <summary>
    /// Runs <paramref name="script" /> in <paramref name="webView" />'s current page. When the engine fails because the
    /// page went away (or the engine cancelled the run), it is logged at Debug level; the next completed navigation runs
    /// the script again.
    /// </summary>
    /// <param name="webView">The web view whose page runs the script.</param>
    /// <param name="script">The script.</param>
    /// <param name="scriptName">What the script is, for the log ("URL watcher script").</param>
    /// <returns>Whether the script ran.</returns>
    Task<bool> TryRunAsync(IWorkshopWebView webView, string script, string scriptName);

    /// <summary>
    /// Awaits <paramref name="task" />, which an event started and can't await, and logs its failure as an error.
    /// </summary>
    /// <param name="task">The work.</param>
    /// <param name="action">What the work does, for the log ("add a Workshop item to the queue").</param>
    void Observe(Task task, string action);
}