using System.IO.Abstractions;

using Microsoft.Extensions.Options;

using QMM.Core.LoadFailures.Abstractions;
using QMM.Core.LoadFailures.Models;
using QMM.Core.Settings.Models;

namespace QMM.Core.LoadFailures.Services;

/// <summary>
/// <see cref="IPlayerLogReader" /> on <see cref="IFileSystem" />. The file is opened for shared reading, because the
/// running game keeps it open.
/// </summary>
public sealed class PlayerLogReader(
    IFileSystem fileSystem,
    IOptionsMonitor<QmmSettings> settings,
    IPlayerLogParser parser) : IPlayerLogReader
{
    /// <summary>
    /// The log's name in the Game data folder.
    /// </summary>
    public const string FileName = "Player.log";

    /// <inheritdoc />
    public async Task<PlayerLogReport?> ReadAsync(CancellationToken cancellationToken = default)
    {
        var folder = settings.CurrentValue.GameDataFolder;
        if (string.IsNullOrWhiteSpace(folder))
        {
            return null;
        }

        var path = fileSystem.Path.Combine(folder, FileName);
        if (!fileSystem.File.Exists(path))
        {
            return null;
        }

        var loggedAt = new DateTimeOffset(fileSystem.File.GetLastWriteTimeUtc(path), TimeSpan.Zero);
        await using var stream = fileSystem.FileStream.New(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        var text = await reader.ReadToEndAsync(cancellationToken);
        using var lines = new StringReader(text);
        return new PlayerLogReport(loggedAt, parser.Parse(lines), path);
    }
}