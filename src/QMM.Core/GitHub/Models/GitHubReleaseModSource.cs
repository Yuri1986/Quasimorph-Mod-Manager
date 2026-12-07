using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.GitHub.Models;

/// <summary>
/// One mod of a downloaded GitHub release, handed to the installer. Like an archive import, its new folder is the
/// sanitized <c>UniqueModName</c> with <c>-2</c>, <c>-3</c>, ... when that name holds a different mod, and it never
/// adopts a folder by name or <c>UniqueModName</c>. Unlike an archive, a release that holds one mod reuses a folder
/// that state records for the same repository: on a first install any such folder, on an update only the updated
/// mod's own folder. The runner deletes the staging folder, so the per-mod clean-up does nothing.
/// </summary>
/// <param name="SourceFolder">The mod's root in staging.</param>
/// <param name="Source">The GitHub source recorded in state.</param>
/// <param name="IsOnlyModOfRelease">Whether the release holds just this mod; only then is a tracked folder of the
/// repository reused (a mod pack's mods share one repository, so its folders are told apart by name).</param>
/// <param name="TrackedFolder">On an update of a release with one mod, the folder of the one mod being updated: only
/// its state entry counts as this mod, never another entry of the repository (for example one with another
/// pre-release option). <see langword="null" /> on a first install.</param>
public sealed record GitHubReleaseModSource(
    string SourceFolder,
    GitHubModSource Source,
    bool IsOnlyModOfRelease,
    string? TrackedFolder = null)
    : StagedModSource(SourceFolder)
{
    /// <inheritdoc />
    protected override ModSource RecordedSource => Source;

    /// <inheritdoc />
    public override bool IsSameMod(ModStateEntry entry) =>
        IsOnlyModOfRelease
        && entry.Source is GitHubModSource gitHub
        && string.Equals(gitHub.Owner, Source.Owner, StringComparison.OrdinalIgnoreCase)
        && string.Equals(gitHub.Repo, Source.Repo, StringComparison.OrdinalIgnoreCase)
        && (TrackedFolder is null || string.Equals(entry.Folder, TrackedFolder, StringComparison.OrdinalIgnoreCase));
}