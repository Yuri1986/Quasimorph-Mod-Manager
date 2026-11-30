namespace QMM.App.Startup.Abstractions;

/// <summary>
/// The startup sequence (spec "Startup sequence"): the settings check (first-run wizard), then QMM's own update check,
/// then the mod update check. Runs on the UI thread without blocking it; each step awaits the previous one.
/// </summary>
public interface IStartupSequence
{
    /// <summary>
    /// Runs the steps once the main window is open. The two update checks are skipped when turned off in Settings.
    /// </summary>
    Task RunAsync(CancellationToken cancellationToken = default);
}