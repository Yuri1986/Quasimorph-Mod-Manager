using System.Globalization;
using System.IO.Abstractions;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Exceptions;
using QMM.Core.Time.Abstractions;

namespace QMM.Core.Storage.Services;

/// <summary>
/// <see cref="IJsonFileStore{T}" /> on top of <see cref="IFileSystem" />. Saves write a temporary file in the same
/// folder, flush it to disk and then move it over the target, so the target is either the old or the new file.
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

    private readonly IFileSystem _fileSystem;
    private readonly IClock _clock;
    private readonly IReadOnlyList<IJsonFileMigration<T>> _migrations;

    public JsonFileStore(IFileSystem fileSystem, IClock clock, IEnumerable<IJsonFileMigration<T>> migrations)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(migrations);

        _fileSystem = fileSystem;
        _clock = clock;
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

        var temporaryPath = $"{fullPath}.tmp-{Guid.NewGuid():N}";
        try
        {
            var stream = _fileSystem.FileStream.New(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await using (stream.ConfigureAwait(false))
            {
                await stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
                stream.Flush(flushToDisk: true);
            }

            _fileSystem.File.Move(temporaryPath, fullPath, overwrite: true);
        }
        catch
        {
            DeleteQuietly(temporaryPath);
            throw;
        }
    }

    private static (JsonObject? Content, int Version, ParseProblem? Problem) Parse(string text)
    {
        JsonNode? node;
        try
        {
            node = JsonNode.Parse(text);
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
            MoveAsideAsCorrupt(path, problem!.Reason, problem.Exception);
        }
        else if (version > CurrentVersion)
        {
            throw new JsonFileVersionTooNewException(path, version, CurrentVersion);
        }
    }

    private JsonFileCorruptException MoveAsideAsCorrupt(string path, string reason, Exception? innerException)
    {
        var stamp = _clock.UtcNow.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        var backupPath = $"{path}.corrupt-{stamp}";
        for (var suffix = 1; _fileSystem.File.Exists(backupPath); suffix++)
        {
            backupPath = string.Create(CultureInfo.InvariantCulture, $"{path}.corrupt-{stamp}_{suffix}");
        }

        _fileSystem.File.Move(path, backupPath);
        return new JsonFileCorruptException(path, backupPath, reason, innerException);
    }

    private void DeleteQuietly(string path)
    {
        try
        {
            _fileSystem.File.Delete(path);
        }
        catch (IOException)
        {
            // The temporary file is only litter; the original error is the one that matters.
        }
        catch (UnauthorizedAccessException)
        {
            // Same as above.
        }
    }

    private sealed record ParseProblem(string Reason, Exception? Exception);
}