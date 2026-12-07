namespace QMM.Core.Installation.Models;

/// <summary>
/// The outcome of <c>IModInstaller.InstallAsync</c>.
/// </summary>
/// <param name="Status">Installed or cancelled.</param>
/// <param name="Folder">The mod's folder name under the mods folder.</param>
/// <param name="UniqueModName">The mod's <c>UniqueModName</c>.</param>
/// <param name="TargetReason">Why that folder was chosen.</param>
/// <param name="RestoredUserFiles">User files copied back from the previous version, relative to the folder.</param>
/// <param name="ReplacedFolders">Other folders with the same <c>UniqueModName</c> that were sent to the trash.</param>
/// <param name="AddedToLoadOrder">Whether <c>Order</c> in <c>modprefs.json</c> now holds the mod.</param>
/// <param name="MissingDependencies">Dependencies that no folder in the mods folder provides.</param>
/// <param name="Warnings">Things the user should know, in plain words (for example "not in the load order").</param>
public sealed record ModInstallResult(
    ModInstallStatus Status,
    string Folder,
    string UniqueModName,
    TargetFolderReason TargetReason,
    IReadOnlyList<string> RestoredUserFiles,
    IReadOnlyList<string> ReplacedFolders,
    bool AddedToLoadOrder,
    IReadOnlyList<string> MissingDependencies,
    IReadOnlyList<string> Warnings)
{
    /// <summary>
    /// The result of an install the user cancelled at the duplicate check: nothing changed.
    /// </summary>
    public static ModInstallResult Cancelled(string folder, string uniqueModName, TargetFolderReason targetReason) =>
        new(ModInstallStatus.Cancelled, folder, uniqueModName, targetReason, [], [], false, [], []);
}