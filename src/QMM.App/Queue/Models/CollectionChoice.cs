namespace QMM.App.Queue.Models;

/// <summary>
/// The answer to the dialog that asks which items of a Workshop collection to queue.
/// </summary>
public enum CollectionChoice
{
    /// <summary>
    /// Queue only the items that aren't installed.
    /// </summary>
    AddMissing,

    /// <summary>
    /// Queue every item.
    /// </summary>
    AddAll,

    /// <summary>
    /// Queue nothing.
    /// </summary>
    Cancel,
}