using System.Globalization;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Installation.Models;

/// <summary>
/// Base of the sources whose mods are staged from a download or an archive (GitHub releases, archive and folder
/// imports): no title or update baseline of their own, no adopting or reusing a folder by its name, a new folder named
/// after the sanitized <c>UniqueModName</c> with <c>-2</c>, <c>-3</c>, ... for a clash, and no per-mod clean-up (the
/// caller deletes the whole staging folder).
/// </summary>
/// <param name="SourceFolder">The mod's root in staging.</param>
public abstract record StagedModSource(string SourceFolder) : IModSource
{
    /// <inheritdoc />
    public string Title => string.Empty;

    /// <inheritdoc />
    ModSource IModSource.Source => RecordedSource;

    /// <inheritdoc />
    public DateTimeOffset? TimeUpdated => null;

    /// <inheritdoc />
    public bool AdoptsByUniqueModName => false;

    /// <summary>
    /// The source recorded in state.
    /// </summary>
    protected abstract ModSource RecordedSource { get; }

    /// <inheritdoc />
    public abstract bool IsSameMod(ModStateEntry entry);

    /// <inheritdoc />
    public bool IsOwnFolderName(string folder) => false;

    /// <inheritdoc />
    public string GetNewFolderName(ModManifest manifest) => string.Empty;

    /// <inheritdoc />
    public string GetNumberedFolderName(string folderName, int number) =>
        string.Create(CultureInfo.InvariantCulture, $"{folderName}-{number}");

    /// <inheritdoc />
    public Task CleanUpAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}