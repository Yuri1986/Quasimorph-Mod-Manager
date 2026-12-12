using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Abstractions;

/// <summary>
/// Reinstalls Workshop and GitHub mods through the install path (spec "Mod updates"): fresh details from Steam (whose
/// <c>time_updated</c> becomes the baseline), one batched SteamCMD download, then each item; and each GitHub
/// repository's newest release. Used both to update outdated mods and to sync mods with an unknown baseline. The
/// caller has already passed the operation guard.
/// </summary>
public interface IModUpdater
{
    /// <summary>
    /// Reinstalls <paramref name="mods" /> into their own folders. Archive, manual and pinned mods are skipped.
    /// The mods of one repository are installed together. When Steam's details can't be read, no Workshop mod is
    /// reinstalled (its baseline would be lost); each is reported as failed.
    /// </summary>
    /// <param name="mods">The mods to reinstall.</param>
    /// <param name="progress">Receives a short description of the current step.</param>
    /// <param name="items">Receives each item's stage: every item starts <see cref="ModUpdateItemStage.Waiting" />
    /// and ends updated, failed or cancelled. Workshop items are downloading during the one SteamCMD call, and those still
    /// open when the first outcome arrives are installing; a GitHub group stays downloading until its end state, and
    /// its install steps show only in <paramref name="progress" />.</param>
    /// <param name="cancellationToken">Stops the download or install in progress.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<ModUpdateResult> UpdateAsync(
        IReadOnlyList<InstalledMod> mods,
        IProgress<string>? progress = null,
        IProgress<ModUpdateItemProgress>? items = null,
        CancellationToken cancellationToken = default);
}