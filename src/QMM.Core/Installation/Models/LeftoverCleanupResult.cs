namespace QMM.Core.Installation.Models;

/// <summary>
/// What <c>IInstallLeftoverCleaner.CleanAsync</c> did.
/// </summary>
/// <param name="DeletedCopies">The <c>*.qmm-tmp</c> folders deleted.</param>
/// <param name="TrashedOldVersions">The <c>*.qmm-old</c> folders sent to the trash.</param>
/// <param name="RestoredFolders">The mod folders put back from <c>*.qmm-old</c>.</param>
/// <param name="Failures">The leftovers that couldn't be cleaned, with the reason.</param>
public sealed record LeftoverCleanupResult(
    IReadOnlyList<string> DeletedCopies,
    IReadOnlyList<string> TrashedOldVersions,
    IReadOnlyList<string> RestoredFolders,
    IReadOnlyList<string> Failures);