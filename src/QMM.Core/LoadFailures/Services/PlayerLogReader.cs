using System.IO.Abstractions;

using Microsoft.Extensions.Options;

using QMM.Core.GameDetection.Models;
using QMM.Core.LoadFailures.Abstractions;
using QMM.Core.LoadFailures.Models;
using QMM.Core.Settings.Models;

namespace QMM.Core.LoadFailures.Services;

/// <summary>
/// <see cref="IPlayerLogReader" /> on <see cref="IFileSystem" />. The file is opened for shared reading, because the
/// running game keeps it open.
/// </summary>
public sealed class PlayerLogReader : IPlayerLogReader
{
    /// <summary>
    /// The log's name in the Game data folder.
    /// </summary>
    public const string FileName = QuasimorphGame.PlayerLogFileName;

    private readonly IFileSystem _fileSystem;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly IPlayerLogParser _parser;

    public PlayerLogReader(
        IFileSystem fileSystem,
        IOptionsMonitor<QmmSettings> settings,
        IPlayerLogParser parser)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(parser);
        _fileSystem = fileSystem;
        _settings = settings;
        _parser = parser;
    }

    /// <inheritdoc />
    public async Task<PlayerLogReport?> ReadAsync(CancellationToken cancellationToken = default)
    {
        var folder = _settings.CurrentValue.GameDataFolder;
        if (string.IsNullOrWhiteSpace(folder))
        {
            return null;
        }

        var path = _fileSystem.Path.Combine(folder, FileName);
        if (!_fileSystem.File.Exists(path))
        {
            return null;
        }

        var loggedAt = new DateTimeOffset(_fileSystem.File.GetLastWriteTimeUtc(path), TimeSpan.Zero);
        var stream = _fileSystem.FileStream.New(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        await using var streamScope = stream.ConfigureAwait(false);
        using var reader = new StreamReader(stream);
        var failures = await _parser.ParseAsync(reader, cancellationToken).ConfigureAwait(false);
        return new PlayerLogReport(loggedAt, failures, path);
    }
}