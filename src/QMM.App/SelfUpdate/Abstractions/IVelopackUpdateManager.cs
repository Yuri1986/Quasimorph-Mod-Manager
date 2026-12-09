using QMM.App.SelfUpdate.Models;
using QMM.Core.Settings.Models;

using Velopack;

namespace QMM.App.SelfUpdate.Abstractions;

/// <summary>
/// The parts of Velopack's <see cref="UpdateManager" /> QMM uses, on Velopack's GitHub source for
/// <c>ProductInfo.UpdateRepository</c> (spec "QMM self-update", Velopack feed). A thin adapter, so the update logic can
/// be tested without an installed copy.
/// </summary>
public interface IVelopackUpdateManager
{
    /// <summary>
    /// Whether Velopack installed the running copy (the install kind).
    /// </summary>
    bool IsInstalled { get; }

    /// <summary>
    /// Asks the release feed for a newer version.
    /// </summary>
    /// <param name="channel">The update channel; the feed offers only its releases.</param>
    /// <returns>The update, if any, and whether the channel has no release yet.</returns>
    Task<VelopackUpdateCheck> CheckForUpdatesAsync(QmmUpdateChannel channel);

    /// <summary>
    /// Downloads and verifies <paramref name="update" /> (delta packages where available).
    /// </summary>
    Task DownloadUpdatesAsync(UpdateInfo update, QmmUpdateChannel channel, Action<int> progress, CancellationToken cancellationToken);

    /// <summary>
    /// Starts Velopack's updater, which waits for QMM to exit, applies <paramref name="release" /> and starts QMM again.
    /// The caller then shuts QMM down.
    /// </summary>
    void ApplyOnExitAndRestart(VelopackAsset release);
}