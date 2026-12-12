namespace QMM.App.Setup.Abstractions;

/// <summary>
/// Opens the first-run wizard (the Settings window and the startup check).
/// </summary>
public interface IFirstRunWizardOpener
{
    /// <summary>
    /// Runs the detectors, shows the wizard and completes when it has closed and what follows it has finished: a
    /// SteamCMD download stopped by the close has been reported, and after Finish the
    /// <see cref="IFirstRunWizardFollowUp" /> (the library scan) has run.
    /// </summary>
    /// <param name="cancellationToken">
    /// Passed to the <see cref="IFirstRunWizardFollowUp" />, so the work after Finish stops when QMM exits. The wizard
    /// itself stays open until the user closes it.
    /// </param>
    Task OpenAsync(CancellationToken cancellationToken = default);
}