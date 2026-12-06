namespace QMM.App.Startup.Abstractions;

/// <summary>
/// Runs QMM's startup steps (<see cref="IStartupStep" />) one after another once the main window is open: the
/// install clean-up, the library's startup scan, the mod lists, the download queue, then the startup sequence. A
/// failing step is logged and the next one still runs, so nothing here throws.
/// </summary>
public interface IStartupCoordinator
{
    /// <summary>
    /// Runs every step in order, each after the previous one has finished.
    /// </summary>
    Task RunAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the steps that follow a finished first-run wizard (the startup scan), in order. The wizard opener awaits
    /// it through <see cref="Setup.Abstractions.IFirstRunWizardFollowUp" />.
    /// </summary>
    Task RunAfterFirstRunWizardAsync(CancellationToken cancellationToken = default);
}