namespace QMM.App.Installation.Abstractions;

/// <summary>
/// Cleans up interrupted installs in the mods folder at startup (spec Rule 2).
/// </summary>
public interface IStartupInstallCleanup
{
    /// <summary>
    /// Cleans the configured mods folder's leftovers. Does nothing when the mods folder isn't set or doesn't exist
    /// (the setup banner explains that). File system failures are logged, not thrown.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task RunAsync(CancellationToken cancellationToken = default);
}