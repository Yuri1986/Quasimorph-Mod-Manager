namespace QMM.App.Setup.Abstractions;

/// <summary>
/// Decides at startup whether the first-run wizard is needed, and opens it.
/// </summary>
public interface IFirstRunCheck
{
    /// <summary>
    /// Opens the wizard when <c>settings.json</c> doesn't exist or a required setting is invalid. Call it once the main
    /// window is open.
    /// </summary>
    /// <param name="cancellationToken">
    /// Cancelled when QMM exits; passed on to the wizard's follow-up (<see cref="IFirstRunWizardFollowUp" />).
    /// </param>
    Task RunAsync(CancellationToken cancellationToken = default);
}