namespace QMM.App.Library.Models;

/// <summary>
/// What happens to the staged load-order edits when a scan's load order arrives.
/// </summary>
public enum StagedEdits
{
    /// <summary>
    /// The staged edits stay, when there are any (after an ordinary scan).
    /// </summary>
    Keep,

    /// <summary>
    /// The staged copy starts again from the file (after Clean up, which wrote the file).
    /// </summary>
    Discard,
}