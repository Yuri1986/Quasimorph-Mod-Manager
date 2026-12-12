namespace QMM.Core.Settings.Models;

/// <summary>
/// Where a setting's value is kept, which decides how the startup log shows it.
/// </summary>
public enum SettingStorage
{
    /// <summary>
    /// A property of <see cref="QmmSettings" />: <c>settings.json</c> with its overrides. Its value is logged.
    /// </summary>
    Settings,

    /// <summary>
    /// The GitHub token's protected storage, outside <see cref="QmmSettings" />. Only whether it is set is logged.
    /// </summary>
    GitHubTokenStore,
}