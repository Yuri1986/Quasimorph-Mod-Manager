namespace QMM.App.Setup.Abstractions;

/// <summary>
/// Opens the first-run wizard (the Settings window and the startup check).
/// </summary>
public interface IFirstRunWizardOpener
{
    /// <summary>
    /// Runs the detectors, shows the wizard and completes when it closes.
    /// </summary>
    Task OpenAsync();

    /// <summary>
    /// Raised after the wizard closed through Finish, which saved its settings, so the library can scan the mods
    /// folder that the startup scan skipped while the settings were invalid (acceptance test 1).
    /// </summary>
    event EventHandler? Finished;
}