namespace QMM.Core.Settings.Models;

/// <summary>
/// What happened when <c>settings.json</c> was last read.
/// </summary>
public enum SettingsFileStatus
{
    /// <summary>
    /// The file was read.
    /// </summary>
    Loaded,

    /// <summary>
    /// There is no file yet (first run); defaults apply.
    /// </summary>
    Missing,

    /// <summary>
    /// The file couldn't be parsed; it was moved aside and defaults apply.
    /// </summary>
    Corrupt,

    /// <summary>
    /// A newer QMM wrote the file; it is left untouched, defaults apply and saving is refused.
    /// </summary>
    TooNew,

    /// <summary>
    /// The file couldn't be read (locked, no permission); defaults apply.
    /// </summary>
    Unreadable,
}