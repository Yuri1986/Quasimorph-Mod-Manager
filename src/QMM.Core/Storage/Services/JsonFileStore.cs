using System.Globalization;
using System.IO.Abstractions;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using Microsoft.Extensions.Logging;

using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Exceptions;
using QMM.Core.Time.Abstractions;

namespace QMM.Core.Storage.Services;

/// <summary>
/// <see cref="IJsonFileStore{T}" /> on top of <see cref="IFileSystem" />. Saves write a temporary file in the same
/// folder, flush it to disk and then move it over the target, so the target is either the old or the new file.
/// A corrupt file found by a save is moved aside and logged as a warning with its new path. <see cref="CopyAside" />
/// uses the same backup name.
/// </summary>
/// <typeparam name="T">The file's content.</typeparam>
public sealed class JsonFileStore<T> : IJsonFileStore<T>
    where T : class
{
    /// <summary>
    /// The name of the version property every QMM JSON file starts with.
    /// </summary>
    public const string VersionProperty = "schemaVersion";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    private const string TemporarySuffix = ".tmp-";

    private readonly IFileSystem _fileSystem;
    private readonly IClock _clock;
    private readonly IAtomicFileWriter _writer;
    private readonly IFreePathFinder _freePathFinder;
    private readonly IReadOnlyList<IJsonFileMigration<T>> _migrations;
    private readonly ILogger<JsonFileStore<T>> _logger;

    public JsonFileStore(
        IFileSystem fileSystem,
        IClock clock,
        IAtomicFileWriter writer,
        IFreePathFinder freePathFinder,
        IEnumerable<IJsonFileMigration<T>> migrations,
        ILogger<JsonFileStore<T>> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(freePathFinder);
        ArgumentNullException.ThrowIfNull(migrations);
        ArgumentNullException.ThrowIfNull(logger);

        _fileSystem = fileSystem;
        _clock = clock;
        _writer = writer;
        _freePathFinder = freePathFinder;
        _logger = logger;
        _migrations = [.. migrations.OrderBy(migration => migration.FromVersion)];
        for (var i = 0; i < _migrations.Count; i++)
        {
            if (_migrations[i].FromVersion != i + 1)
            {
                throw new ArgumentException(
                    $"Migrations for {typeof(T).Name} must cover versions 1, 2, 3, ... once each without gaps.",
                    nameof(migrations));
            }
        }
    }

    /// <inheritdoc />
    public int CurrentVersion => _migrations.Count + 1;

    /// <inheritdoc />
    public async Task<T?> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!_fileSystem.File.Exists(path))
        {
            return null;
        }

        var text = await _fileSystem.File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        var (content, version, problem) = Parse(text);
        if (content is null)
        {
            throw MoveAsideAsCorrupt(path, problem!.Reason, problem.Exception);
        }

        if (version > CurrentVersion)
        {
            throw new JsonFileVersionTooNewException(path, version, CurrentVersion);
        }

        for (var step = version; step < CurrentVersion; step++)
        {
            content = _migrations[step - 1].Migrate(content);
        }

        T? value;
        try
        {
            value = content.Deserialize<T>(SerializerOptions);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            // NotSupportedException: a polymorphic value (state.json's "source") without its "kind" discriminator.
            throw MoveAsideAsCorrupt(path, "its content doesn't match the expected shape", exception);
        }

        return value ?? throw MoveAsideAsCorrupt(path, "its content is null", null);
    }

    /// <inheritdoc />
    public async Task SaveAsync(string path, T value, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(value);

        var bytes = Serialize(value);

        var fullPath = _fileSystem.Path.GetFullPath(path);
        var folder = _fileSystem.Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(folder))
        {
            _fileSystem.Directory.CreateDirectory(folder);
        }

        if (_fileSystem.File.Exists(fullPath))
        {
            await GuardExistingFileAsync(fullPath, cancellationToken).ConfigureAwait(false);
        }

        await _writer.WriteAsync(
                fullPath,
                TemporarySuffix,
                (stream, token) => stream.WriteAsync(bytes, token).AsTask(),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public string CopyAside(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var backupPath = FindBackupPath(path);
        _fileSystem.File.Copy(path, backupPath);
        return backupPath;
    }

    private static (JsonObject? Content, int Version, ParseProblem? Problem) Parse(string text)
    {
        JsonNode? node;
        try
        {
            // A repeated property would otherwise only fail at the first lookup, with an ArgumentException.
            node = JsonNode.Parse(text, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false });
        }
        catch (JsonException exception)
        {
            return (null, 0, new ParseProblem("it isn't valid JSON", exception));
        }

        if (node is not JsonObject content)
        {
            return (null, 0, new ParseProblem("it isn't a JSON object", null));
        }

        if (content[VersionProperty] is not JsonValue versionValue
            || !versionValue.TryGetValue<int>(out var version)
            || version < 1)
        {
            return (null, 0, new ParseProblem($"it has no valid {VersionProperty}", null));
        }

        content.Remove(VersionProperty);
        return (content, version, null);
    }

    private byte[] Serialize(T value)
    {
        if (JsonSerializer.SerializeToNode(value, SerializerOptions) is not JsonObject properties)
        {
            throw new InvalidOperationException($"{typeof(T).Name} must serialize to a JSON object.");
        }

        if (properties.ContainsKey(VersionProperty))
        {
            throw new InvalidOperationException($"{typeof(T).Name} must not have a {VersionProperty} property.");
        }

        var document = new JsonObject { [VersionProperty] = CurrentVersion };
        foreach (var (name, property) in properties.ToList())
        {
            properties.Remove(name);
            document[name] = property;
        }

        return Encoding.UTF8.GetBytes(document.ToJsonString(SerializerOptions));
    }

    private async Task GuardExistingFileAsync(string path, CancellationToken cancellationToken)
    {
        var (content, version, problem) = Parse(await _fileSystem.File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false));
        if (content is null)
        {
            // Saving replaces the file, so its content is moved aside first; nothing else records that, so log it.
            // A failed move throws out of SaveAsync, and its caller logs that.
            var moved = MoveAsideAsCorrupt(path, problem!.Reason, problem.Exception);
            _logger.LogWarning(
                problem.Exception,
                "{JsonFile} was unreadable ({Reason}) and was moved to {BackupPath} before saving",
                path,
                problem.Reason,
                moved.BackupPath);
        }
        else if (version > CurrentVersion)
        {
            throw new JsonFileVersionTooNewException(path, version, CurrentVersion);
        }
    }

    private JsonFileCorruptException MoveAsideAsCorrupt(string path, string reason, Exception? innerException)
    {
        var backupPath = FindBackupPath(path);
        _fileSystem.File.Move(path, backupPath);
        return new JsonFileCorruptException(path, backupPath, reason, innerException);
    }

    private string FindBackupPath(string path)
    {
        var stamp = _clock.UtcNow.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        return _freePathFinder.Find(attempt => attempt == 0
            ? $"{path}.corrupt-{stamp}"
            : string.Create(CultureInfo.InvariantCulture, $"{path}.corrupt-{stamp}_{attempt}"));
    }

    private sealed record ParseProblem(string Reason, Exception? Exception);
}