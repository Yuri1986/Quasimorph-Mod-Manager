namespace QMM.Core.ModLists.Models;

/// <summary>
/// What happened when <c>modlists.json</c> was read.
/// </summary>
public enum ModListsLoadStatus
{
    /// <summary>
    /// The file was read.
    /// </summary>
    Loaded,

    /// <summary>
    /// There is no file yet; there are no lists.
    /// </summary>
    Missing,

    /// <summary>
    /// The file couldn't be parsed; it was moved aside and there are no lists. Saving writes a new file.
    /// </summary>
    Corrupt,

    /// <summary>
    /// A newer QMM wrote the file; it is left untouched and must not be saved over.
    /// </summary>
    TooNew,

    /// <summary>
    /// The file couldn't be read (locked, no permission); it may be intact and must not be saved over.
    /// </summary>
    Unreadable,
}