namespace QMM.App.ModLists.Abstractions;

/// <summary>
/// Runs a change of the mod lists that saves <c>modlists.json</c>, and reports a save that failed: logged and shown as
/// "Can't save the mod lists". The change itself already applies for this run.
/// </summary>
public interface IModListSaveReporter
{
    /// <summary>
    /// Runs <paramref name="save" />; returns whether the lists file was written. A JSON, I/O or access error is logged
    /// and shown; any other exception is passed on.
    /// </summary>
    Task<bool> TrySaveAsync(Func<Task> save);
}