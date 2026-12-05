using System.Globalization;
using System.IO.Abstractions;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdDownloadFolderProbe" /> on <see cref="IFileSystem" />. Idea from SoftKnight Workshop Manager's
/// <c>InstallationService.DownloadSucceeded</c> (Apache-2.0); no code copied.
/// </summary>
public sealed class SteamCmdDownloadFolderProbe(IFileSystem fileSystem, SteamCmdOptions options) : ISteamCmdDownloadFolderProbe
{
    /// <inheritdoc />
    public string? FindDownloadedItem(string steamCmdFolder, ulong id, DateTimeOffset notBefore)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(steamCmdFolder);

        var folder = fileSystem.Path.Combine(
            steamCmdFolder,
            "steamapps",
            "workshop",
            "content",
            options.AppId.ToString(CultureInfo.InvariantCulture),
            id.ToString(CultureInfo.InvariantCulture));
        if (!fileSystem.Directory.Exists(folder))
        {
            return null;
        }

        // Some file systems store times coarsely (FAT: 2 s), so a small tolerance keeps a fresh download from looking old.
        var threshold = notBefore.UtcDateTime - options.DownloadFolderTimeTolerance;
        var newest = fileSystem.Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Select(file => fileSystem.File.GetLastWriteTimeUtc(file))
            .DefaultIfEmpty(DateTime.MinValue)
            .Max();
        return newest != DateTime.MinValue && newest >= threshold ? folder : null;
    }
}