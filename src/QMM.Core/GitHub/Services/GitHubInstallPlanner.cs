using QMM.Core.AppData.Abstractions;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Import.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubInstallPlanner" />: <c>UniqueModName</c>s match exactly; folder names compare the way the OS
/// compares paths (<see cref="IAppDataLocation.PathComparison" />), like the keys of <c>state.json</c>.
/// </summary>
public sealed class GitHubInstallPlanner : IGitHubInstallPlanner
{
    /// <summary>
    /// Why an update fails for a mod of a mod pack that the new release no longer contains, after
    /// "&lt;title&gt;: " (spec "Mod updates", Check details).
    /// </summary>
    public const string NoLongerInReleaseReason = "the release no longer contains this mod.";

    /// <summary>
    /// Why an update fails for a mod of an update group whose <c>modmanifest.json</c> can't be read, after
    /// "&lt;title&gt;: " (spec "Mod updates", Check details).
    /// </summary>
    public const string UnreadableManifestReason = "its modmanifest.json can't be read, so it can't be matched to the release.";

    private readonly StringComparison _folderComparison;

    public GitHubInstallPlanner(IAppDataLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        _folderComparison = location.PathComparison;
    }

    /// <inheritdoc />
    public IReadOnlyList<GitHubPlannedMod> PlanFirstInstall(
        IReadOnlyList<FoundModRoot> selected,
        GitHubModSource recorded,
        GitHubReleaseShape shape)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(recorded);
        return [.. selected.Select(root => new GitHubPlannedMod(
            LabelOf(root),
            new GitHubReleaseModSource(root.Path, recorded, shape, _folderComparison),
            null,
            []))];
    }

    /// <inheritdoc />
    public GitHubPlannedMod PlanOnlyMod(InstalledMod mod, FoundModRoot root, GitHubModSource recorded)
    {
        ArgumentNullException.ThrowIfNull(mod);
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(recorded);
        return new GitHubPlannedMod(
            LabelOf(root),
            new GitHubReleaseModSource(root.Path, recorded, GitHubReleaseShape.SingleMod, _folderComparison, mod.Folder),
            mod.DisplayTitle(),
            []);
    }

    /// <inheritdoc />
    public GitHubUpdatePlan PlanGroup(IReadOnlyList<InstalledMod> mods, ImportPackage package, GitHubModSource recorded)
    {
        // Roots of other groups and mods never installed are left out; each mod goes into its own recorded folder
        // (TrackedFolder, so a folder the user renamed updates in place and another copy's folder is never used).
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(package);
        ArgumentNullException.ThrowIfNull(recorded);
        var plan = new List<GitHubPlannedMod>();
        var errors = new List<string>();
        var planned = new Dictionary<string, List<InstalledMod>>(StringComparer.Ordinal);
        foreach (var mod in mods)
        {
            if (mod.UniqueModName is not { } uniqueModName)
            {
                errors.Add($"{mod.DisplayTitle()}: {UnreadableManifestReason}");
                continue;
            }

            var root = package.Roots.FirstOrDefault(candidate => string.Equals(candidate.UniqueModName, uniqueModName, StringComparison.Ordinal));
            if (root is null)
            {
                errors.Add($"{mod.DisplayTitle()}: {NoLongerInReleaseReason}");
                continue;
            }

            // Two installed copies of one mod in one group: the release's copy installs once, into the first copy's folder,
            // and the duplicate check decides about the other, which is named in a warning unless it was replaced.
            if (planned.TryGetValue(uniqueModName, out var otherCopies))
            {
                otherCopies.Add(mod);
                continue;
            }

            otherCopies = [];
            planned[uniqueModName] = otherCopies;

            var own = (GitHubModSource)mod.Source;
            plan.Add(new GitHubPlannedMod(
                LabelOf(root),
                new GitHubReleaseModSource(
                    root.Path,
                    own with
                    {
                        AssetPattern = recorded.AssetPattern,
                        Tag = recorded.Tag,
                        PublishedAt = recorded.PublishedAt,
                    },
                    GitHubReleaseShape.ModPack,
                    _folderComparison,
                    mod.Folder),
                mod.DisplayTitle(),
                otherCopies));
        }

        List<string> leftOut = [.. package.Roots
            .Where(root => root.UniqueModName is null || !planned.ContainsKey(root.UniqueModName))
            .Select(LabelOf)];
        return new GitHubUpdatePlan(plan, errors, leftOut);
    }

    private static string LabelOf(FoundModRoot root) => root.UniqueModName ?? root.RelativePath;
}