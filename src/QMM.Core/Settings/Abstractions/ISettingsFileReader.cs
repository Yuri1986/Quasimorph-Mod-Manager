using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Abstractions;

/// <summary>
/// Reads <c>&lt;AppData&gt;/settings.json</c> for the configuration and remembers what happened, so the UI can say
/// when the file was unusable and defaults apply.
/// </summary>
public interface ISettingsFileReader
{
    /// <summary>
    /// The result of the last <see cref="Read" />, or <see langword="null" /> before the first one.
    /// </summary>
    SettingsFileReadResult? LastResult { get; }

    /// <summary>
    /// Reads the file, or takes the content the settings store just saved (<see cref="ISavedSettingsHandoff" />). Never
    /// throws for a missing, corrupt, too new or unreadable file; the status says which.
    /// </summary>
    SettingsFileReadResult Read();
}