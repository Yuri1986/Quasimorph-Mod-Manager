namespace QMM.Core.Installation.Models;

/// <summary>
/// The outcome of <c>IInstallBookkeeper.RecordAsync</c>.
/// </summary>
/// <param name="Recorded">Whether <c>state.json</c> now holds the mod.</param>
/// <param name="ReplacedFolders">The replaced folders that were sent to the trash.</param>
/// <param name="AddedToLoadOrder">Whether <c>Order</c> in <c>modprefs.json</c> now holds the mod.</param>
/// <param name="Warnings">What failed, in plain words, in the order it happened.</param>
public sealed record InstallBookkeeping(
    bool Recorded,
    IReadOnlyList<string> ReplacedFolders,
    bool AddedToLoadOrder,
    IReadOnlyList<string> Warnings);