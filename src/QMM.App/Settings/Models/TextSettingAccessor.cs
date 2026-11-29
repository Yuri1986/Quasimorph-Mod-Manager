using QMM.Core.Settings.Models;

namespace QMM.App.Settings.Models;

/// <summary>
/// How a setting edited as text is read from the effective settings, applied to a draft and written to
/// <c>settings.json</c>.
/// </summary>
/// <param name="Read">The setting's value as the text shown.</param>
/// <param name="Apply">Puts the text into a draft; returns a reason when the text can't be parsed, else
/// <see langword="null" />.</param>
/// <param name="Write">Puts the text into the file's content.</param>
public sealed record TextSettingAccessor(
    Func<QmmSettings, string> Read,
    Func<QmmSettings, string, string?> Apply,
    Func<SettingsFile, string, SettingsFile> Write);