namespace QMM.Core.Queue.Models;

/// <summary>
/// What one line of the Add by ID/URL box is.
/// </summary>
public enum ModInputKind
{
    /// <summary>
    /// A Steam Workshop ID, typed or taken from a Workshop URL. It may turn out to be a collection.
    /// </summary>
    Workshop,

    /// <summary>
    /// A GitHub repository, its releases page or one release.
    /// </summary>
    GitHub,

    /// <summary>
    /// Anything else; <see cref="ClassifiedInput.Reason" /> says why.
    /// </summary>
    Rejected,
}