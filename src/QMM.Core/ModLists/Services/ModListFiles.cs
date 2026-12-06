using System.IO.Abstractions;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Exceptions;
using QMM.Core.ModLists.Models;

namespace QMM.Core.ModLists.Services;

/// <summary>
/// <see cref="IModListFiles" /> as JSON (<see cref="ModListFile" />) through <see cref="IFileSystem" />.
/// </summary>
public sealed partial class ModListFiles : IModListFiles
{
    // A shared list is a few kilobytes; anything far larger isn't one.
    private const long MaxFileBytes = 1024 * 1024;

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly IFileSystem _fileSystem;

    public ModListFiles(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public async Task ExportAsync(string path, ModList list, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(list);

        var file = new ModListFile(ModListFile.FormatName, ModListFile.CurrentVersion, list.Name, list.Mods);
        try
        {
            await _fileSystem.File.WriteAllTextAsync(path, JsonSerializer.Serialize(file, SerializerOptions), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ModListFileException($"Can't write {path}: {exception.Message}", exception);
        }
    }

    /// <inheritdoc />
    public async Task<ModList> ImportAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        ModListFile? file;
        try
        {
            if (_fileSystem.FileInfo.New(path).Length > MaxFileBytes)
            {
                throw new ModListFileException($"{path} is too large to be a QMM mod list.");
            }

            file = JsonSerializer.Deserialize<ModListFile>(
                await _fileSystem.File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false),
                SerializerOptions);
        }
        catch (JsonException exception)
        {
            throw new ModListFileException($"{path} isn't a QMM mod list: it isn't valid JSON.", exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ModListFileException($"Can't read {path}: {exception.Message}", exception);
        }

        if (file is null || file.Format != ModListFile.FormatName)
        {
            throw new ModListFileException($"{path} isn't a QMM mod list.");
        }

        if (file.Version > ModListFile.CurrentVersion)
        {
            throw new ModListFileException($"{path} was made by a newer QMM. Update QMM to import it.");
        }

        if (string.IsNullOrWhiteSpace(file.Name))
        {
            throw new ModListFileException($"{path} has no list name.");
        }

        var mods = (file.Mods ?? [])
            .Where(entry => entry is not null && !string.IsNullOrWhiteSpace(entry.UniqueModName))
            .Select(Clean)
            .DistinctBy(entry => entry.UniqueModName, StringComparer.Ordinal)
            .ToList();
        return new ModList(file.Name.Trim(), mods);
    }

    // Keeps only a repository that looks like owner/repo, so an imported list can't smuggle another URL into the queue.
    private static ModListEntry Clean(ModListEntry entry) => entry with
    {
        UniqueModName = entry.UniqueModName.Trim(),
        Title = string.IsNullOrWhiteSpace(entry.Title) ? null : entry.Title.Trim(),
        GitHubRepository = entry.GitHubRepository is { } repository && RepositoryPattern().IsMatch(repository)
            ? repository
            : null,
    };

    [GeneratedRegex(@"^[A-Za-z0-9-]{1,39}/[A-Za-z0-9._-]{1,100}$", RegexOptions.CultureInvariant)]
    private static partial Regex RepositoryPattern();
}