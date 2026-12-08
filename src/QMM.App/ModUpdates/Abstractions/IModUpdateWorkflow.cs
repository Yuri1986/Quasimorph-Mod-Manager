using QMM.Core.Library.Models;

namespace QMM.App.ModUpdates.Abstractions;

/// <summary>
/// The mod update commands (spec "Mod updates" and "Startup sequence", step 3): the startup check, Mods → Check for mod
/// updates, Mods → Update all, Mods → Sync all unknown, and each library row's Update and Sync. Each runs its operation
/// through the guard and the operation tracker, and asks the library to scan again after mods changed. The caller runs
/// one at a time (<c>ModUpdatesViewModel</c> ignores a command while another runs).
/// </summary>
public interface IModUpdateWorkflow
{
    /// <summary>
    /// The startup check: skipped silently when the check's settings are invalid (the setup banner explains why).
    /// Failures are quiet (logged, plus a status-bar note), and the dialog shows only when a mod is outdated.
    /// </summary>
    Task CheckOnStartupAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mods → Check for mod updates: the same dialog, or "All mods are up to date". Failures show an error dialog.
    /// </summary>
    Task CheckAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mods → Update all: checks, then updates every outdated mod without asking which.
    /// </summary>
    Task UpdateAllAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// A row's Update: reinstalls <paramref name="mods" /> (the Update operation).
    /// </summary>
    Task UpdateAsync(IReadOnlyList<InstalledMod> mods, IProgress<string>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// A row's Sync: reinstalls <paramref name="mods" /> so they get a baseline (the Sync unknown operation).
    /// </summary>
    Task SyncAsync(IReadOnlyList<InstalledMod> mods, IProgress<string>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mods → Sync all unknown: confirms, then reinstalls every Workshop mod with an unknown baseline.
    /// </summary>
    Task SyncAllUnknownAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// After a finished first-run wizard (issue #136): when Workshop mods with an unknown baseline were found, asks
    /// whether to sync them all ("Yes, sync all") or leave them to the user ("No, I'll choose"), and syncs them on yes
    /// (the Sync unknown operation). Asks nothing when there are none, when the Sync unknown settings are invalid, or
    /// when the scan fails (logged).
    /// </summary>
    Task OfferSyncAfterSetupAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default);
}