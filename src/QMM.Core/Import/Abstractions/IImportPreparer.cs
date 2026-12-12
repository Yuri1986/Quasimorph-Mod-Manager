using QMM.Core.Import.Exceptions;
using QMM.Core.Import.Models;

namespace QMM.Core.Import.Abstractions;

/// <summary>
/// Puts an archive's or a folder's contents into a staging folder and finds the mods in it. The caller installs the
/// mods it wants and then deletes <see cref="ImportPackage.StagingFolder" /> through <see cref="IStagingArea" />.
/// </summary>
public interface IImportPreparer
{
    /// <summary>
    /// Extracts <paramref name="archivePath" /> (a <c>.zip</c>, <c>.tar.gz</c> or <c>.tgz</c>) safely and finds its
    /// mods. The package's source is <c>archive</c> with the file name, its SHA-256 and the import time.
    /// </summary>
    /// <exception cref="ModImportException">The file is a <c>.7z</c>/<c>.rar</c> or another unsupported type, can't
    /// be extracted safely, or holds no mod, or the staging folder can't be created or written. The staging folder is
    /// already deleted.</exception>
    Task<ImportPackage> PrepareArchiveAsync(string archivePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies <paramref name="folderPath" /> (never moves it) and finds its mods, under the same caps as an archive.
    /// Links inside it are skipped. The package's source is <c>archive</c> with the folder's name and no SHA-256.
    /// </summary>
    /// <exception cref="ModImportException">The folder doesn't exist, is too big or holds no mod, or the
    /// staging folder can't be created or written. The staging folder is already deleted.</exception>
    Task<ImportPackage> PrepareFolderAsync(string folderPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Prepares a dropped path whose kind isn't known: a folder like <see cref="PrepareFolderAsync" />, anything else
    /// like <see cref="PrepareArchiveAsync" />. Whether it is a folder is asked off the caller's thread.
    /// </summary>
    /// <exception cref="ModImportException">As for the folder or the archive.</exception>
    Task<ImportPackage> PrepareAsync(string path, CancellationToken cancellationToken = default);
}