using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.Models;

/// <summary>
/// The editors of one settings form, with typed access to the ones the form handles by name, so no form downcasts.
/// </summary>
/// <param name="All">Every editor, in the order shown.</param>
/// <param name="Folders">The folder editors among <paramref name="All" />, whose "Create folder" the form handles.</param>
/// <param name="GameFolder">The game folder.</param>
/// <param name="ModsFolder">The mods folder; its empty box shows the folder derived from the game folder.</param>
/// <param name="GameDataFolder">The game data folder.</param>
/// <param name="SteamCmdFolder">The SteamCMD folder, which "Download SteamCMD" installs into.</param>
/// <param name="Accent">The accent colour.</param>
/// <param name="Theme">The theme.</param>
public sealed record SettingEditorSet(
    IReadOnlyList<SettingEditorViewModel> All,
    IReadOnlyList<FolderSettingViewModel> Folders,
    FolderSettingViewModel GameFolder,
    FolderSettingViewModel ModsFolder,
    FolderSettingViewModel GameDataFolder,
    FolderSettingViewModel SteamCmdFolder,
    EnumChoiceSettingViewModel<AccentSetting> Accent,
    EnumChoiceSettingViewModel<ThemeSetting> Theme);