using System.IO.Abstractions;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Tests.Common.Installation.Services;

/// <summary>
/// <see cref="IModSource" /> for tests. With a Workshop ID it behaves like a Workshop item (tracked by ID, adopts
/// <c>"&lt;id&gt; ..."</c> folders and manual folders with the same <c>UniqueModName</c>, new folder
/// <c>"&lt;id&gt; &lt;title&gt;"</c>); without one like an archive (new folder = the sanitized
/// <c>UniqueModName</c>). Clean-up deletes the source folder and is recorded.
/// </summary>
public sealed class FakeModSource : IModSource
{
    private readonly IFileSystem _fileSystem;
    private readonly ulong? _workshopId;

    public FakeModSource(IFileSystem fileSystem, string sourceFolder, string title, ulong? workshopId)
    {
        _fileSystem = fileSystem;
        SourceFolder = sourceFolder;
        Title = title;
        _workshopId = workshopId;
    }

    /// <summary>
    /// How many times <see cref="CleanUpAsync" /> ran.
    /// </summary>
    public int CleanUpCalls { get; private set; }

    /// <inheritdoc />
    public string SourceFolder { get; }

    /// <inheritdoc />
    public string Title { get; }

    /// <inheritdoc />
    public ModSource Source => _workshopId is { } id
        ? new WorkshopModSource(id)
        : new ArchiveModSource("mod.zip", new string('0', 64), new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    /// <inheritdoc />
    public DateTimeOffset? TimeUpdated { get; set; }

    /// <inheritdoc />
    public bool AdoptsByUniqueModName => _workshopId is not null;

    /// <inheritdoc />
    public bool IsSameMod(ModStateEntry entry) => _workshopId is { } id && entry.Source is WorkshopModSource workshop && workshop.WorkshopId == id;

    /// <inheritdoc />
    public bool IsOwnFolderName(string folder) =>
        _workshopId is { } id && (folder == id.ToString(System.Globalization.CultureInfo.InvariantCulture)
            || folder.StartsWith($"{id} ", StringComparison.Ordinal));

    /// <inheritdoc />
    public string GetNewFolderName(ModManifest manifest) => _workshopId is { } id ? $"{id} {Title}".Trim() : string.Empty;

    /// <inheritdoc />
    public string GetNumberedFolderName(string folderName, int number) =>
        _workshopId is null ? $"{folderName}-{number}" : $"{folderName} ({number})";

    /// <inheritdoc />
    public Task CleanUpAsync(CancellationToken cancellationToken)
    {
        CleanUpCalls++;
        if (_fileSystem.Directory.Exists(SourceFolder))
        {
            _fileSystem.Directory.Delete(SourceFolder, recursive: true);
        }

        return Task.CompletedTask;
    }
}