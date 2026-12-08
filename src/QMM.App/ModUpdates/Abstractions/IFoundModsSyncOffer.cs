namespace QMM.App.ModUpdates.Abstractions;

/// <summary>
/// The offer, after a finished first-run wizard, to sync every Workshop mod with an unknown baseline that the library
/// found (issue #136), run like the other mod update commands (one at a time, its step in the status bar).
/// </summary>
public interface IFoundModsSyncOffer
{
    /// <summary>
    /// Asks whether to sync the found mods, and syncs them on yes (<see cref="IModUpdateWorkflow.OfferSyncAfterSetupAsync" />).
    /// </summary>
    Task OfferSyncAfterSetupAsync(CancellationToken cancellationToken = default);
}