using System.Globalization;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.GitHub.Models;

/// <summary>
/// One mod of a downloaded GitHub release, handed to the installer. Like an archive import, its new folder is the
/// sanitized <c>UniqueModName</c> with <c>-2</c>, <c>-3</c>, ... when that name holds a different mod, and it never
/// adopts a folder by name or <c>UniqueModName</c>. Unlike an archive, an update of a release that holds one mod
/// reuses the folder state records for the same repository. The runner deletes the staging folder, so the per-mod
/// clean-up does nothing.
/// </summary>
/// <param name="SourceFolder">The mod's root in staging.</param>
/// <param name="Source">The GitHub source recorded in state.</param>
/// <param name="IsOnlyModOfRelease">Whether the release holds just this mod; only then is the repository's tracked
/// folder reused (a mod pack's mods share one repository, so its folders are told apart by name).</param>
public sealed record GitHubReleaseModSource(string SourceFolder, GitHubModSource Source, bool IsOnlyModOfRelease) : IModSource
{
    /// <inheritdoc />
    public string Title => string.Empty;

    /// <inheritdoc />
    ModSource IModSource.Source => Source;

    /// <inheritdoc />
    public DateTimeOffset? TimeUpdated => null;

    /// <inheritdoc />
    public bool AdoptsByUniqueModName => false;

    /// <inheritdoc />
    public bool IsSameMod(ModSource recorded) =>
        IsOnlyModOfRelease
        && recorded is GitHubModSource gitHub
        && string.Equals(gitHub.Owner, Source.Owner, StringComparison.OrdinalIgnoreCase)
        && string.Equals(gitHub.Repo, Source.Repo, StringComparison.OrdinalIgnoreCase);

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