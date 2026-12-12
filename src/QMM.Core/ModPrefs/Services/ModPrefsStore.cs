using System.IO.Abstractions;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.Core.GameDetection.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModPrefs.Abstractions;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.ModPrefs.Models;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Abstractions;

namespace QMM.Core.ModPrefs.Services;

/// <summary>
/// <see cref="IModPrefsStore" /> on <see cref="IFileSystem" />. The file is handled as a <see cref="JsonObject" />, so
/// keys QMM doesn't know survive a write. An existing file is backed up first (<see cref="IModPrefsBackup" />).
/// Singleton: it owns the lock that serializes writes (a disposable).
/// </summary>
public sealed class ModPrefsStore : IModPrefsStore, IDisposable
{
    /// <summary>
    /// The file's name in the Game data folder.
    /// </summary>
    public const string FileName = QuasimorphGame.ModPrefsFileName;

    private const string OrderKey = "Order";
    private const string DisabledKey = "Disabled";

    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    private readonly IFileSystem _fileSystem;
    private readonly IAtomicFileWriter _writer;
    private readonly IModPrefsBackup _backup;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly ILogger<ModPrefsStore> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public ModPrefsStore(
        IFileSystem fileSystem,
        IAtomicFileWriter writer,
        IModPrefsBackup backup,
        IOptionsMonitor<QmmSettings> settings,
        ILogger<ModPrefsStore> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(backup);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _writer = writer;
        _backup = backup;
        _settings = settings;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModLoadOrder?> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (GetPath() is not { } path)
        {
            return null;
        }

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var (_, order) = await ReadAsync(path, cancellationToken).ConfigureAwait(false);
            return order;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<ModPrefsUpdate> UpdateAsync(Func<ModLoadOrder, ModLoadOrder> change, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (GetPath() is not { } path)
        {
            return ModPrefsUpdate.NotConfigured;
        }

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var (document, current) = await ReadAsync(path, cancellationToken).ConfigureAwait(false);
            var changed = change(current);
            var unchanged = current.Order.SequenceEqual(changed.Order, StringComparer.Ordinal)
                && current.Disabled.SequenceEqual(changed.Disabled, StringComparer.Ordinal);
            if (unchanged && _fileSystem.File.Exists(path))
            {
                return ModPrefsUpdate.Unchanged(changed);
            }

            document[OrderKey] = ToArray(changed.Order);
            document[DisabledKey] = ToArray(changed.Disabled);
            if (_fileSystem.File.Exists(path))
            {
                _backup.Create(path);
            }

            await WriteAtomicallyAsync(path, document, cancellationToken).ConfigureAwait(false);
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(
                    "Wrote {ModPrefsPath}: {OrderCount} in Order, {DisabledCount} disabled",
                    path,
                    changed.Order.Count,
                    changed.Disabled.Count);
            }

            return unchanged ? ModPrefsUpdate.Unchanged(changed) : ModPrefsUpdate.Changed(changed);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _lock.Dispose();

    private static JsonArray ToArray(IEnumerable<string> values) => [.. values.Select(value => JsonValue.Create(value))];

    private string? GetPath()
    {
        var folder = _settings.CurrentValue.GameDataFolder;
        return string.IsNullOrWhiteSpace(folder) ? null : _fileSystem.Path.Combine(folder, FileName);
    }

    private async Task<(JsonObject Document, ModLoadOrder Order)> ReadAsync(string path, CancellationToken cancellationToken)
    {
        if (!_fileSystem.File.Exists(path))
        {
            return ([], new ModLoadOrder([], []));
        }

        JsonNode? node;
        try
        {
            var text = await _fileSystem.File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            node = JsonNode.Parse(
                text,
                documentOptions: new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip,
                    // A repeated key would otherwise only fail at the first lookup, with an ArgumentException.
                    AllowDuplicateProperties = false,
                });
        }
        catch (JsonException exception)
        {
            throw new ModPrefsUnreadableException(path, "it isn't valid JSON", exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ModPrefsUnreadableException(path, exception.Message, exception);
        }

        return node is not JsonObject document
            ? throw new ModPrefsUnreadableException(path, "it isn't a JSON object")
            : ((JsonObject Document, ModLoadOrder Order))(document, new ModLoadOrder(ReadList(path, document, OrderKey), ReadList(path, document, DisabledKey)));
    }

    private static List<string> ReadList(string path, JsonObject document, string key)
    {
        var node = document[key];
        if (node is null)
        {
            return [];
        }

        if (node is not JsonArray array)
        {
            throw new ModPrefsUnreadableException(path, $"\"{key}\" isn't a list");
        }

        var values = new List<string>(array.Count);
        foreach (var item in array)
        {
            if (item is not JsonValue value || !value.TryGetValue<string>(out var text))
            {
                throw new ModPrefsUnreadableException(path, $"\"{key}\" holds something other than names");
            }

            values.Add(text);
        }

        return values;
    }

    private async Task WriteAtomicallyAsync(string path, JsonObject document, CancellationToken cancellationToken)
    {
        var bytes = Encoding.UTF8.GetBytes(document.ToJsonString(WriteOptions));
        await _writer.WriteAsync(
                path,
                (stream, token) => stream.WriteAsync(bytes, token).AsTask(),
                cancellationToken)
            .ConfigureAwait(false);
    }
}