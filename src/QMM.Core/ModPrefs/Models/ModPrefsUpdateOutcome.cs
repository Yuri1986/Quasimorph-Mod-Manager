namespace QMM.Core.ModPrefs.Models;

/// <summary>
/// How an update of <c>modprefs.json</c> ended (<c>IModPrefsStore.UpdateAsync</c>).
/// </summary>
public enum ModPrefsUpdateOutcome
{
    /// <summary>
    /// The Game data folder setting is empty: nothing was read or written.
    /// </summary>
    NotConfigured,

    /// <summary>
    /// The change left <c>Order</c> and <c>Disabled</c> as they were. Nothing was written, except that a missing file
    /// was created.
    /// </summary>
    Unchanged,

    /// <summary>
    /// The change gave <c>Order</c> or <c>Disabled</c> new content, and the file was written.
    /// </summary>
    Changed,
}