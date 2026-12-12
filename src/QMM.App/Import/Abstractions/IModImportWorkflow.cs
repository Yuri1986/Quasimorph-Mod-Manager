namespace QMM.App.Import.Abstractions;

/// <summary>
/// Installs the mods in an archive or a folder (spec "From archive"): the operation guard, the one-time trust notice,
/// safe extraction or copy into staging, the choice of mods when there are several, the install path for each, and
/// the staging folder's deletion. Errors are shown in dialogs, not thrown.
/// </summary>
public interface IModImportWorkflow
{
    /// <summary>
    /// Imports a <c>.zip</c>, <c>.tar.gz</c> or <c>.tgz</c>.
    /// </summary>
    /// <returns>Whether at least one mod was installed (so the library should be scanned again).</returns>
    Task<bool> ImportArchiveAsync(string archivePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Imports an unpacked folder; the folder is copied, never moved.
    /// </summary>
    /// <returns>Whether at least one mod was installed.</returns>
    Task<bool> ImportFolderAsync(string folderPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Imports a dropped path: a folder like <see cref="ImportFolderAsync" />, anything else like
    /// <see cref="ImportArchiveAsync" />. Which one it is is asked off the UI thread.
    /// </summary>
    /// <returns>Whether at least one mod was installed.</returns>
    Task<bool> ImportDroppedAsync(string path, CancellationToken cancellationToken = default);
}