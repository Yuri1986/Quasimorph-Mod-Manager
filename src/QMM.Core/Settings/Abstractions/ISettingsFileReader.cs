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
    /// Reads the file. Never throws for a missing, corrupt, too new or unreadable file; the status says which.
    /// </summary>
    SettingsFileReadResult Read();

    /// <summary>
    /// Makes the next <see cref="Read" /> return <paramref name="saved" /> as the loaded content without reading the
    /// file. The settings store calls it right after it wrote <paramref name="saved" />, so the configuration reload
    /// that follows a save needs no file access.
    /// </summary>
    void UseSaved(SettingsFile saved);

    /// <summary>
    /// Drops the content <see cref="UseSaved" /> handed over if no <see cref="Read" /> has taken it, so a reload that
    /// failed before reading can't make a later reload return it.
    /// </summary>
    void ForgetSaved();
}