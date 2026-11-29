namespace QMM.App.Setup.Abstractions;

/// <summary>
/// Opens the first-run wizard (File → Run first-run wizard, the Settings window, and the startup check).
/// </summary>
public interface IFirstRunWizardOpener
{
    /// <summary>
    /// Runs the detectors, shows the wizard and completes when it closes.
    /// </summary>
    Task OpenAsync();
}