using System.Globalization;
using System.IO.Abstractions;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Workshop.Services;

/// <summary>
/// One Workshop item that SteamCMD downloaded, handed to the installer (spec "Install path", steps 3, 6 and 9). It is
/// tracked by its Workshop ID, adopts an untracked <c>"&lt;id&gt;"</c> or <c>"&lt;id&gt; ..."</c> folder and an
/// untracked manual folder with the same <c>UniqueModName</c>, and numbers a taken new name <c>" (2)"</c>,
/// <c>" (3)"</c>, ... Its clean-up deletes SteamCMD's copy, but only inside the SteamCMD folder.
/// </summary>
public sealed class WorkshopItemSource : IModSource
{
    private readonly IFileSystem _fileSystem;
    private readonly WorkshopModSource _source;
    private readonly string _idText;
    private readonly string _newFolderName;
    private readonly string? _steamCmdFolder;

    /// <summary>
    /// Creates the source.
    /// </summary>
    /// <param name="fileSystem">Used to delete the download.</param>
    /// <param name="source">The Workshop item, recorded in <c>state.json</c> as it is: a fresh download is unpinned, a
    /// restored backup keeps the pin it had.</param>
    /// <param name="downloadFolder">The folder SteamCMD reported for the item.</param>
    /// <param name="title">The title from Steam; empty when unknown.</param>
    /// <param name="timeUpdated">The <c>time_updated</c> from the same API answer, or <see langword="null" />.</param>
    /// <param name="newFolderName">The sanitized folder name for a new install.</param>
    /// <param name="steamCmdFolder">The SteamCMD folder; the download is only deleted inside it.</param>
    public WorkshopItemSource(
        IFileSystem fileSystem,
        WorkshopModSource source,
        string downloadFolder,
        string title,
        DateTimeOffset? timeUpdated,
        string newFolderName,
        string? steamCmdFolder)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(downloadFolder);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(newFolderName);

        _fileSystem = fileSystem;
        _source = source;
        _idText = source.WorkshopId.ToString(CultureInfo.InvariantCulture);
        SourceFolder = downloadFolder;
        Title = title;
        TimeUpdated = timeUpdated;
        _newFolderName = newFolderName;
        _steamCmdFolder = steamCmdFolder;
    }

    /// <summary>
    /// The Workshop ID.
    /// </summary>
    public ulong WorkshopId => _source.WorkshopId;

    /// <inheritdoc />
    public string SourceFolder { get; }

    /// <inheritdoc />
    public string Title { get; }

    /// <inheritdoc />
    public ModSource Source => _source;

    /// <inheritdoc />
    public DateTimeOffset? TimeUpdated { get; }

    /// <inheritdoc />
    public bool AdoptsByUniqueModName => true;

    /// <inheritdoc />
    public bool IsSameMod(ModStateEntry entry) => entry.Source is WorkshopModSource workshop && workshop.WorkshopId == WorkshopId;

    /// <inheritdoc />
    public bool IsOwnFolderName(string folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        return folder == _idText || folder.StartsWith(_idText + " ", StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public string GetNewFolderName(ModManifest manifest) => _newFolderName;

    /// <inheritdoc />
    public string GetNumberedFolderName(string folderName, int number) =>
        string.Create(CultureInfo.InvariantCulture, $"{folderName} ({number})");

    /// <inheritdoc />
    public async Task CleanUpAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsInsideSteamCmdFolder())
        {
            return;
        }

        // A recursive delete is synchronous, so it runs on the thread pool, off the caller's (UI) thread.
        await Task.Run(
            () =>
            {
                if (_fileSystem.Directory.Exists(SourceFolder))
                {
                    _fileSystem.Directory.Delete(SourceFolder, recursive: true);
                }
            },
            cancellationToken).ConfigureAwait(false);
    }

    private bool IsInsideSteamCmdFolder()
    {
        if (string.IsNullOrWhiteSpace(_steamCmdFolder))
        {
            return false;
        }

        var path = _fileSystem.Path;
        var relative = path.GetRelativePath(path.GetFullPath(_steamCmdFolder), path.GetFullPath(SourceFolder));
        return relative != "."
            && !path.IsPathRooted(relative)
            && relative != ".."
            && !relative.StartsWith(".." + path.DirectorySeparatorChar, StringComparison.Ordinal)
            && !relative.StartsWith(".." + path.AltDirectorySeparatorChar, StringComparison.Ordinal);
    }
}