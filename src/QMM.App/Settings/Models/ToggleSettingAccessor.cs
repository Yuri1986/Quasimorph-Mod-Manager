using QMM.Core.Settings.Models;

namespace QMM.App.Settings.Models;

/// <summary>
/// How an on/off setting is read from the effective settings, applied to a draft and written to <c>settings.json</c>.
/// </summary>
public sealed record ToggleSettingAccessor(
    Func<QmmSettings, bool> Read,
    Action<QmmSettings, bool> Apply,
    Func<SettingsFile, bool, SettingsFile> Write);