using QMM.Core.Installation.Models;

namespace QMM.Core.Installation.Abstractions;

/// <summary>
/// Cleans up what an interrupted safe swap left in the mods folder (spec Rule 2).
/// </summary>
public interface IInstallLeftoverCleaner
{
    /// <summary>
    /// Deletes every <c>*.qmm-tmp</c> folder (an unfinished copy). Trashes every <c>*.qmm-old</c> folder whose mod
    /// folder exists, and renames one whose mod folder is missing back into place (the swap stopped between its two
    /// renames). A folder that can't be cleaned is logged and skipped. A missing mods folder is ignored.
    /// </summary>
    Task<LeftoverCleanupResult> CleanAsync(string modsFolder, CancellationToken cancellationToken = default);
}