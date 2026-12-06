namespace QMM.App.Setup.Abstractions;

/// <summary>
/// What runs after the first-run wizard was closed through Finish, which saved its settings: the library scans the
/// mods folder that the startup scan skipped while the settings were invalid (acceptance test 1).
/// <see cref="IFirstRunWizardOpener.OpenAsync" /> awaits it, so whatever comes after the wizard (the startup update
/// checks, for example) starts only once it has finished.
/// </summary>
public interface IFirstRunWizardFollowUp
{
    /// <summary>
    /// Runs the follow-up work. Never throws: a failure is logged.
    /// </summary>
    Task RunAsync(CancellationToken cancellationToken = default);
}