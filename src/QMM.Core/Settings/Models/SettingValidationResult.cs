namespace QMM.Core.Settings.Models;

/// <summary>
/// The outcome of validating one setting.
/// </summary>
/// <param name="Key">The setting.</param>
/// <param name="IsValid">Whether the setting can be used.</param>
/// <param name="Reason">
/// Why it can't, naming the setting and the path, for example <c>"Mods folder: &lt;path&gt; doesn't exist"</c>;
/// <see langword="null" /> when valid.
/// </param>
/// <param name="CreatableFolder">
/// A missing folder whose parent exists, so QMM can offer to create it (see <c>IMissingFolderCreator</c>);
/// otherwise <see langword="null" />.
/// </param>
public sealed record SettingValidationResult(SettingKey Key, bool IsValid, string? Reason, string? CreatableFolder);