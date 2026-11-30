namespace QMM.App.Startup.Abstractions;

/// <summary>
/// Step 2 of the startup sequence: QMM's own update check (spec "QMM self-update").
/// </summary>
public interface IStartupSelfUpdateCheck
{
    /// <summary>
    /// Checks for a newer QMM and offers it. Network failures are quiet (logged, plus a status-bar note).
    /// </summary>
    /// <returns><see langword="true" /> when the user accepted an update and QMM is restarting, so the remaining startup
    /// steps run after the restart instead.</returns>
    Task<bool> RunAsync(CancellationToken cancellationToken = default);
}