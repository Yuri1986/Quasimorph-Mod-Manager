using QMM.Core.Library.Models;

namespace QMM.App.ModBackups.Abstractions;

/// <summary>
/// Backs up installed mods as zips with QMM's metadata (spec "Mod backups"): one mod to a file the user picks, several
/// to a folder the user picks, each under its default name. Call it on the UI thread.
/// </summary>
public interface IModBackupWorkflow
{
    /// <summary>
    /// Backs up <paramref name="mods" />. Mods without a valid manifest are left out and named in the summary. Failures
    /// don't stop the others and are shown together at the end.
    /// </summary>
    /// <returns>How many backups were written; 0 when the user cancelled the picker.</returns>
    Task<int> BackUpAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default);
}