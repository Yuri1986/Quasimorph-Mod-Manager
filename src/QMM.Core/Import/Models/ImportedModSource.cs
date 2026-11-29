using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Import.Models;

/// <summary>
/// One mod of an archive or folder import, handed to the installer. It never reuses a folder by its name or by state:
/// its folder is the sanitized <c>UniqueModName</c> (or the same mod's folder of that name), and a folder with the same
/// <c>UniqueModName</c> elsewhere goes to the duplicate check. The whole staging folder is deleted by the import once
/// every selected mod is done, so the per-mod clean-up does nothing.
/// </summary>
/// <param name="SourceFolder">The mod's root in staging.</param>
/// <param name="Source">The archive source recorded in state.</param>
public sealed record ImportedModSource(string SourceFolder, ArchiveModSource Source) : IModSource
{
    /// <inheritdoc />
    public string Title => string.Empty;

    /// <inheritdoc />
    ModSource IModSource.Source => Source;

    /// <inheritdoc />
    public DateTimeOffset? TimeUpdated => null;

    /// <inheritdoc />
    public bool AdoptsByUniqueModName => false;

    /// <inheritdoc />
    public bool IsSameMod(ModSource recorded) => false;

    /// <inheritdoc />
    public bool IsOwnFolderName(string folder) => false;

    /// <inheritdoc />
    public string GetNewFolderName(ModManifest manifest) => string.Empty;

    /// <inheritdoc />
    public string GetNumberedFolderName(string folderName, int number) =>
        string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{folderName}-{number}");

    /// <inheritdoc />
    public Task CleanUpAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}