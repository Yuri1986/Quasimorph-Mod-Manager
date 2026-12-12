using QMM.Core.Settings.Models;

namespace QMM.App.Settings.Models;

/// <summary>
/// How a setting whose values are an enum is read from the effective settings, applied to a draft and written to
/// <c>settings.json</c>.
/// </summary>
/// <typeparam name="TEnum">The setting's enum.</typeparam>
public sealed record ChoiceSettingAccessor<TEnum>(
    Func<QmmSettings, TEnum> Read,
    Action<QmmSettings, TEnum> Apply,
    Func<SettingsFile, TEnum, SettingsFile> Write)
    where TEnum : struct, Enum;