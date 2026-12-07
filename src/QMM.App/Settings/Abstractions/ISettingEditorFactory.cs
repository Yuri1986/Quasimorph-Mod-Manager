using QMM.App.Settings.Models;

namespace QMM.App.Settings.Abstractions;

/// <summary>
/// Creates the editors of the Settings window and the first-run wizard.
/// </summary>
public interface ISettingEditorFactory
{
    /// <summary>
    /// One editor per setting of the spec's settings table, in its order, except the GitHub token (protected storage,
    /// F17).
    /// </summary>
    SettingEditorSet CreateAll();

    /// <summary>
    /// The wizard's editors: Game folder, Mods folder, Game data folder, SteamCMD folder, Accent colour and Theme.
    /// </summary>
    SettingEditorSet CreateWizardEditors();
}