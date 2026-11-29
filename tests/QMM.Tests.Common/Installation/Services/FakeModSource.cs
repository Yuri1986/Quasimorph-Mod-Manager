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
public sealed class FakeModSource(IFileSystem fileSystem, string sourceFolder, string title, ulong? workshopId) : IModSource
{
    /// <summary>
    /// How many times <see cref="CleanUpAsync" /> ran.
    /// </summary>
    public int CleanUpCalls { get; private set; }

    /// <inheritdoc />
    public string SourceFolder => sourceFolder;

    /// <inheritdoc />
    public string Title => title;

    /// <inheritdoc />
    public ModSource Source => workshopId is { } id
        ? new WorkshopModSource(id)
        : new ArchiveModSource("mod.zip", new string('0', 64), new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    /// <inheritdoc />
    public DateTimeOffset? TimeUpdated { get; set; }

    /// <inheritdoc />
    public bool AdoptsByUniqueModName => workshopId is not null;

    /// <inheritdoc />
    public bool IsSameMod(ModSource recorded) => workshopId is { } id && recorded is WorkshopModSource workshop && workshop.WorkshopId == id;

    /// <inheritdoc />
    public bool IsOwnFolderName(string folder) =>
        workshopId is { } id && (folder == id.ToString(System.Globalization.CultureInfo.InvariantCulture)
            || folder.StartsWith($"{id} ", StringComparison.Ordinal));

    /// <inheritdoc />
    public string GetNewFolderName(ModManifest manifest) => workshopId is { } id ? $"{id} {title}".Trim() : string.Empty;

    /// <inheritdoc />
    public string GetNumberedFolderName(string folderName, int number) =>
        workshopId is null ? $"{folderName}-{number}" : $"{folderName} ({number})";

    /// <inheritdoc />
    public Task CleanUpAsync(CancellationToken cancellationToken)
    {
        CleanUpCalls++;
        if (fileSystem.Directory.Exists(sourceFolder))
        {
            fileSystem.Directory.Delete(sourceFolder, recursive: true);
        }

        return Task.CompletedTask;
    }
}