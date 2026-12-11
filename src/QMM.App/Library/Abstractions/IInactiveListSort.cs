namespace QMM.App.Library.Abstractions;

/// <summary>
/// The Inactive list's sort menu (issue #177), as the startup sees it.
/// </summary>
public interface IInactiveListSort
{
    /// <summary>
    /// Reads the saved order, puts the menu above the Inactive list and sorts it. Call it once, on the UI thread.
    /// </summary>
    Task StartAsync(CancellationToken cancellationToken = default);
}