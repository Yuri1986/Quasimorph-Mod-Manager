using System.Globalization;
using System.IO.Abstractions;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdDownloadFolderProbe" /> on <see cref="IFileSystem" />. Idea from SoftKnight Workshop Manager's
/// <c>InstallationService.DownloadSucceeded</c> (Apache-2.0); no code copied.
/// </summary>
public sealed class SteamCmdDownloadFolderProbe : ISteamCmdDownloadFolderProbe
{
    private readonly IFileSystem _fileSystem;
    private readonly SteamCmdOptions _options;

    public SteamCmdDownloadFolderProbe(IFileSystem fileSystem, SteamCmdOptions options)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(options);
        _fileSystem = fileSystem;
        _options = options;
    }

    /// <inheritdoc />
    public string? FindDownloadedItem(string steamCmdFolder, ulong id, DateTimeOffset notBefore)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(steamCmdFolder);

        var folder = _fileSystem.Path.Combine(
            steamCmdFolder,
            "steamapps",
            "workshop",
            "content",
            _options.AppId.ToString(CultureInfo.InvariantCulture),
            id.ToString(CultureInfo.InvariantCulture));
        if (!_fileSystem.Directory.Exists(folder))
        {
            return null;
        }

        // Some file systems store times coarsely (FAT: 2 s), so a small tolerance keeps a fresh download from looking old.
        var threshold = notBefore.UtcDateTime - _options.DownloadFolderTimeTolerance;
        DateTime newest;
        try
        {
            newest = _fileSystem.Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Select(file => _fileSystem.File.GetLastWriteTimeUtc(file))
                .DefaultIfEmpty(DateTime.MinValue)
                .Max();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A folder that can't be read (or changes while it is listed) proves nothing: the item has no result.
            return null;
        }

        return newest != DateTime.MinValue && newest >= threshold ? folder : null;
    }
}