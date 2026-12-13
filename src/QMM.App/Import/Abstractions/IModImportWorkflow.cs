namespace QMM.App.Import.Abstractions;

/// <summary>
/// Installs the mods in archives or a folder (spec "From archive"): the operation guard, the one-time trust notice,
/// safe extraction or copy into staging, the choice of mods when there are several, the install path for each, and
/// the staging folder's deletion. Errors are shown in dialogs, not thrown. Several archives or dropped paths are
/// imported one after another; one that fails doesn't stop the others, and one summary follows the last.
/// </summary>
public interface IModImportWorkflow
{
    /// <summary>
    /// Imports one or more <c>.zip</c>, <c>.tar.gz</c> or <c>.tgz</c> files, in order.
    /// </summary>
    /// <returns>Whether at least one mod was installed (so the library should be scanned again).</returns>
    Task<bool> ImportArchivesAsync(IReadOnlyList<string> archivePaths, CancellationToken cancellationToken = default);

    /// <summary>
    /// Imports an unpacked folder; the folder is copied, never moved.
    /// </summary>
    /// <returns>Whether at least one mod was installed.</returns>
    Task<bool> ImportFolderAsync(string folderPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Imports dropped paths, in order: a folder like <see cref="ImportFolderAsync" />, anything else like
    /// <see cref="ImportArchivesAsync" />. Which one each is is asked off the UI thread.
    /// </summary>
    /// <returns>Whether at least one mod was installed.</returns>
    Task<bool> ImportDroppedAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken = default);
}