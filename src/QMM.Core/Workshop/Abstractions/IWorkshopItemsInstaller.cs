using QMM.Core.Workshop.Models;

namespace QMM.Core.Workshop.Abstractions;

/// <summary>
/// Downloads Workshop items with one batched SteamCMD call, then installs each through the install path (spec
/// "Install path", steps 1–9). Used by the download queue and by mod updates. The caller has already passed the
/// operation guard.
/// </summary>
public interface IWorkshopItemsInstaller
{
    /// <summary>
    /// Downloads every requested item, then installs them in request order, yielding each outcome as soon as the item
    /// is done, so the caller can record it before the next one starts. An item that fails doesn't stop the others.
    /// </summary>
    /// <param name="requests">The items, in the order to install them.</param>
    /// <param name="progress">Receives a short description of the current step.</param>
    /// <param name="cancellationToken">Stops SteamCMD and the install in progress.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    IAsyncEnumerable<WorkshopInstallOutcome> InstallAsync(
        IReadOnlyList<WorkshopInstallRequest> requests,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default);
}