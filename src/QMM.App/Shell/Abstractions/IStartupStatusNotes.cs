namespace QMM.App.Shell.Abstractions;

/// <summary>
/// Puts the problems found while starting (an unusable <c>settings.json</c>, an ignored setting override, a log folder fallback) in the status bar.
/// </summary>
public interface IStartupStatusNotes
{
    /// <summary>
    /// Adds a status-bar note for each startup problem. Call it once, after logging has started.
    /// </summary>
    void Publish();
}