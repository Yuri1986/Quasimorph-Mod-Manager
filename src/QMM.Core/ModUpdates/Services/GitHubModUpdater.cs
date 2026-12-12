using QMM.Core.GitHub.Abstractions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Services;

/// <summary>
/// <see cref="IModSourceUpdater" /> for GitHub mods that aren't pinned: one tile and one
/// <see cref="IGitHubReleaseInstaller.UpdateAsync" /> call per update group (a repository and its pre-release choice),
/// grouped like the update check, so each group installs the release the check found for it.
/// </summary>
public sealed class GitHubModUpdater : IModSourceUpdater
{
    private readonly IGitHubReleaseInstaller _installer;

    public GitHubModUpdater(IGitHubReleaseInstaller installer)
    {
        ArgumentNullException.ThrowIfNull(installer);
        _installer = installer;
    }

    /// <inheritdoc />
    public void ReportWaiting(IReadOnlyList<InstalledMod> mods, ModUpdateRunState run)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(run);

        foreach (var repository in Select(mods))
        {
            run.Report(Item(repository), ModUpdateItemStage.Waiting);
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(
        IReadOnlyList<InstalledMod> mods,
        ModUpdateRunState run,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(run);

        foreach (var repository in Select(mods))
        {
            var item = Item(repository);
            run.Report(item, ModUpdateItemStage.Downloading);
            var outcome = await _installer.UpdateAsync([.. repository], progress, cancellationToken).ConfigureAwait(false);
            // A group that installed only partly (a cancelled part is named in its warnings) counts only the mods
            // really updated.
            var recordedTitle = outcome.Status == InstallOutcomeStatus.Installed && outcome.UpdatedTitles is { Count: > 0 } updated
                ? string.Join(", ", updated)
                : item.Title;
            // A group that failed only partly still changed folders: its updated mods count, so the library is
            // refreshed, while the group stays failed.
            if (outcome.Status == InstallOutcomeStatus.Failed && outcome.UpdatedTitles is { Count: > 0 } partly)
            {
                run.CountUpdated(string.Join(", ", partly));
            }

            run.Record(item with { Title = recordedTitle }, outcome.Status, outcome.Error, outcome.Warnings);
        }
    }

    // A pinned mod keeps its copy even when a caller passes it.
    private static List<IGrouping<string, InstalledMod>> Select(IReadOnlyList<InstalledMod> mods) =>
        [.. mods
            .Where(mod => mod.Source is GitHubModSource { Pinned: false })
            .GroupBy(mod => ((GitHubModSource)mod.Source).ReleaseKey, GitHubModSource.KeyComparer)];

    // The same repository with and without pre-releases is two groups, so the second one gets its own tile.
    private static ModUpdateItem Item(IEnumerable<InstalledMod> repository)
    {
        var source = (GitHubModSource)repository.First().Source;
        return new ModUpdateItem(source.ReleaseKey, string.Join(", ", repository.Select(mod => mod.DisplayTitle())), ModUpdateItemKind.GitHub);
    }
}