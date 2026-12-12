using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubReleaseInstaller" />: the release from <see cref="IGitHubReleaseClient" />, its file through
/// <see cref="IGitHubReleasePackageFetcher" /> (one file per asset pattern of an update group's mods), the mods the user
/// picks (first install) or the group's mods (<see cref="IGitHubInstallPlanner" />), then <see cref="IModInstaller" />
/// for each, and one outcome for the whole release.
/// </summary>
public sealed class GitHubReleaseInstaller : IGitHubReleaseInstaller
{
    /// <summary>
    /// The warning for the mods of an update group that weren't updated because their file choice or duplicate check
    /// was cancelled while other mods of the group installed, after "&lt;titles&gt;: " (spec "Mod updates", Check
    /// details).
    /// </summary>
    public const string NotUpdatedCancelledWarning = "not updated (cancelled).";

    /// <summary>
    /// The warning for a second installed copy of a mod in one update group: the release's copy installs once, into
    /// the first copy's folder, after "&lt;title&gt;: " (spec "Mod updates", Check details).
    /// </summary>
    public const string NotUpdatedOtherCopyWarning = "not updated (another copy of this mod was updated).";

    private readonly IGitHubReleaseClient _client;
    private readonly IGitHubChoices _choices;
    private readonly IGitHubReleasePackageFetcher _fetcher;
    private readonly IGitHubInstallPlanner _planner;
    private readonly IModInstaller _installer;
    private readonly StringComparison _folderComparison;
    private readonly ILogger<GitHubReleaseInstaller> _logger;

    public GitHubReleaseInstaller(
        IGitHubReleaseClient client,
        IGitHubChoices choices,
        IGitHubReleasePackageFetcher fetcher,
        IGitHubInstallPlanner planner,
        IModInstaller installer,
        IAppDataLocation location,
        ILogger<GitHubReleaseInstaller> logger)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentNullException.ThrowIfNull(fetcher);
        ArgumentNullException.ThrowIfNull(planner);
        ArgumentNullException.ThrowIfNull(installer);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(logger);
        _client = client;
        _choices = choices;
        _fetcher = fetcher;
        _planner = planner;
        _installer = installer;
        _folderComparison = location.PathComparison;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<GitHubInstallOutcome> InstallAsync(
        GitHubModSource source,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        return InstallReleaseAsync(source, progress, cancellationToken);
    }

    /// <inheritdoc />
    public Task<GitHubInstallOutcome> UpdateAsync(
        IReadOnlyList<InstalledMod> mods,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);
        return mods.Count == 0
            ? throw new ArgumentException("An update needs at least one mod.", nameof(mods))
            : mods.Any(mod => mod.Source is not GitHubModSource)
            ? throw new ArgumentException("Every mod of a GitHub update needs a GitHub source.", nameof(mods))
            : !IsOneUpdateGroup(mods)
            ? throw new ArgumentException(
                "The mods of a GitHub update need one repository and pre-release option, and none may be pinned.",
                nameof(mods))
            : UpdateGroupAsync(mods, progress, cancellationToken);
    }

    // UpdateGroupAsync reads the release with the first mod's source, so every mod must share its repository and
    // pre-release option (ModUpdater groups by ReleaseKey), and none may be pinned (pinned mods are never updated).
    private static bool IsOneUpdateGroup(IReadOnlyList<InstalledMod> mods)
    {
        var key = ((GitHubModSource)mods[0].Source).ReleaseKey;
        return mods.All(mod => mod.Source is GitHubModSource { Pinned: false } source
            && GitHubModSource.KeyComparer.Equals(source.ReleaseKey, key));
    }

    // A first install: the release, its file, then the mods the user picks.
    private async Task<GitHubInstallOutcome> InstallReleaseAsync(
        GitHubModSource source,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var lookup = await ReadReleaseAsync(source, progress, cancellationToken).ConfigureAwait(false);
        return !lookup.IsSuccess
            ? GitHubInstallOutcome.Failed(lookup.Error.Message)
            : await _fetcher.FetchAndInstallAsync(
                source,
                lookup.Release,
                null,
                (recorded, package) => InstallChosenModsAsync(recorded, package, progress, cancellationToken),
                progress,
                cancellationToken).ConfigureAwait(false);
    }

    // An update group: one release, then one download per asset pattern of the group's mods (a repository may ship
    // one file per mod); the mods of each pattern are matched against that file's package. One outcome for the group.
    private async Task<GitHubInstallOutcome> UpdateGroupAsync(
        IReadOnlyList<InstalledMod> mods,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        // Every mod of the group shares the repository and pre-release option (checked in UpdateAsync), so the first
        // mod's source reads the release for all of them.
        var source = (GitHubModSource)mods[0].Source;
        var lookup = await ReadReleaseAsync(source, progress, cancellationToken).ConfigureAwait(false);
        if (!lookup.IsSuccess)
        {
            return GitHubInstallOutcome.Failed(lookup.Error.Message);
        }

        var release = lookup.Release;
        var byAsset = mods.GroupBy(mod => ((GitHubModSource)mod.Source).AssetPattern, StringComparer.Ordinal).ToList();
        var several = byAsset.Count > 1;
        var outcomes = new List<(GitHubInstallOutcome Outcome, string Titles)>();
        foreach (var assetMods in byAsset)
        {
            List<InstalledMod> group = [.. assetMods];
            var titles = TitlesOf(group);
            var outcome = await _fetcher.FetchAndInstallAsync(
                (GitHubModSource)group[0].Source,
                release,
                several ? titles : null,
                (recorded, package) => mods.Count == 1 && package.Roots.Count == 1
                    ? InstallOnlyModAsync(recorded, mods[0], package.Roots[0], progress, cancellationToken)
                    : InstallGroupAsync(recorded, group, package, several, progress, cancellationToken),
                progress,
                cancellationToken).ConfigureAwait(false);
            outcomes.Add((outcome, titles));
        }

        return several ? Combine(outcomes, release.TagName) : outcomes[0].Outcome;
    }

    private static string TitlesOf(IEnumerable<InstalledMod> mods) => string.Join(", ", mods.Select(mod => mod.DisplayTitle()));

    private static string NotUpdatedWarning(string titles) => $"{titles}: {NotUpdatedCancelledWarning}";

    // The outcomes of a group's files, each with the titles of its mods: a cancelled file's mods are named in a
    // warning unless the whole group is cancelled, and only the mods really updated count as updated.
    private static GitHubInstallOutcome Combine(List<(GitHubInstallOutcome Outcome, string Titles)> outcomes, string tag)
    {
        List<string> installed = [.. outcomes.SelectMany(part => part.Outcome.Installed)];
        List<string> updated = [.. outcomes.SelectMany(part => part.Outcome.UpdatedTitles)];
        List<string> errors = [.. outcomes
            .Where(part => part.Outcome.Status == InstallOutcomeStatus.Failed)
            .Select(part => part.Outcome.Error ?? string.Empty)];
        List<string> warnings = [
            .. outcomes.SelectMany(part => part.Outcome.Warnings),
            .. outcomes
                .Where(part => part.Outcome.Status == InstallOutcomeStatus.Cancelled)
                .Select(part => NotUpdatedWarning(part.Titles)),
        ];
        return errors.Count > 0
            ? new GitHubInstallOutcome(InstallOutcomeStatus.Failed, installed, string.Join(" ", errors), warnings, tag, updated)
            : installed.Count > 0
            ? new GitHubInstallOutcome(InstallOutcomeStatus.Installed, installed, null, warnings, tag, updated)
            : GitHubInstallOutcome.Cancelled(tag);
    }

    private async Task<GitHubReleaseLookup> ReadReleaseAsync(
        GitHubModSource source,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        progress?.Report($"Reading the release of {source.FullName}");
        return await _client.GetReleaseAsync(
            source.Owner,
            source.Repo,
            source.Pinned ? source.Tag : null,
            source.ReleaseChannel,
            cancellationToken).ConfigureAwait(false);
    }

    // A first install: the mods the user picks (the picker returns the only mod of a release without asking).
    private async Task<GitHubInstallOutcome> InstallChosenModsAsync(
        GitHubModSource recorded,
        ImportPackage package,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var selected = await _choices.SelectModsAsync(package).ConfigureAwait(false);
        var shape = package.Roots.Count == 1 ? GitHubReleaseShape.SingleMod : GitHubReleaseShape.ModPack;
        return selected.Count == 0
            ? GitHubInstallOutcome.Cancelled(recorded.Tag)
            : await InstallRootsAsync(
                new RootsToInstall(recorded, _planner.PlanFirstInstall(selected, recorded, shape)),
                progress,
                cancellationToken).ConfigureAwait(false);
    }

    // An update group of one mod whose release holds one mod: it goes into that mod's own folder whatever the root's
    // UniqueModName (a renamed mod keeps updating in place), never into another folder of the repository.
    private Task<GitHubInstallOutcome> InstallOnlyModAsync(
        GitHubModSource recorded,
        InstalledMod mod,
        FoundModRoot root,
        IProgress<string>? progress,
        CancellationToken cancellationToken) =>
        InstallRootsAsync(new RootsToInstall(recorded, [_planner.PlanOnlyMod(mod, root, recorded)]), progress, cancellationToken);

    // An update of several mods of a group, or of one mod from a mod pack: the package's mods that match a mod of the
    // group by UniqueModName, each into its own recorded folder (see IGitHubInstallPlanner.PlanGroup).
    private Task<GitHubInstallOutcome> InstallGroupAsync(
        GitHubModSource recorded,
        List<InstalledMod> mods,
        ImportPackage package,
        bool labelErrors,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var name = recorded.FullName;
        var plan = _planner.PlanGroup(mods, package, recorded);
        if (plan.LeftOut.Count > 0 && _logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Updating {Repository} {Tag} leaves out mods of no installed copy in this group: {Mods}", name, recorded.Tag, plan.LeftOut);
        }

        foreach (var error in plan.Errors)
        {
            _logger.LogWarning("Couldn't update a mod from {Repository} {Tag}: {Error}", name, recorded.Tag, error);
        }

        return InstallRootsAsync(new RootsToInstall(recorded, plan.Mods, labelErrors, plan.Errors), progress, cancellationToken);
    }

    // The planned mods one by one. On an update, a mod whose duplicate check is cancelled while another installs is
    // named in a warning, and only the mods installed count as updated.
    private async Task<GitHubInstallOutcome> InstallRootsAsync(
        RootsToInstall roots,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var name = roots.Recorded.FullName;
        var tag = roots.Recorded.Tag;
        var plan = roots.Plan;
        var earlierErrors = roots.EarlierErrors ?? [];
        var installed = new List<string>();
        var updated = new List<string>();
        var cancelled = new List<string>();
        var warnings = new List<string>();
        var errors = new List<string>(earlierErrors);
        var labelled = roots.LabelErrors || plan.Count + earlierErrors.Count > 1;
        foreach (var (label, mod, title, otherCopies) in plan)
        {
            progress?.Report($"Installing {label}");
            try
            {
                var result = await _installer.InstallAsync(mod, cancellationToken).ConfigureAwait(false);
                if (result.Status == ModInstallStatus.Installed)
                {
                    installed.Add(label);
                    warnings.AddRange(result.Warnings);
                    if (title is not null)
                    {
                        updated.Add(title);
                    }

                    var notUpdated = otherCopies
                        .Where(copy => !result.ReplacedFolders.Contains(copy.Folder, StringComparer.FromComparison(_folderComparison)))
                        .Select(copy => copy.DisplayTitle())
                        .ToList();
                    if (notUpdated.Count > 0)
                    {
                        warnings.Add($"{string.Join(", ", notUpdated)}: {NotUpdatedOtherCopyWarning}");
                    }
                }
                else if (title is not null)
                {
                    cancelled.Add(title);
                }
            }
            catch (ModInstallException exception)
            {
                _logger.LogError(exception, "Couldn't install {ModRoot} from {Repository}", label, name);
                errors.Add(labelled ? $"{label}: {exception.Message}" : exception.Message);
            }
        }

        if (installed.Count == 0 && errors.Count == 0)
        {
            return GitHubInstallOutcome.Cancelled(tag);
        }

        if (cancelled.Count > 0)
        {
            warnings.Add(NotUpdatedWarning(string.Join(", ", cancelled)));
        }

        if (errors.Count > 0)
        {
            return new GitHubInstallOutcome(InstallOutcomeStatus.Failed, installed, string.Join(" ", errors), warnings, tag, updated);
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Installed {Repository} {Tag}: {Mods}", name, tag, installed);
        }

        return new GitHubInstallOutcome(InstallOutcomeStatus.Installed, installed, null, warnings, tag, updated);
    }

    /// <summary>
    /// The planned mods of one file of a release, for <see cref="InstallRootsAsync" />.
    /// </summary>
    /// <param name="Recorded">The source to record, which names the repository and the release's tag.</param>
    /// <param name="Plan">The mods to install, in order.</param>
    /// <param name="LabelErrors">Whether each error starts with its mod's label even when there is only one (one of
    /// several files of an update).</param>
    /// <param name="EarlierErrors">Errors found while planning, reported with the install's own.</param>
    private sealed record RootsToInstall(
        GitHubModSource Recorded,
        IReadOnlyList<GitHubPlannedMod> Plan,
        bool LabelErrors = false,
        IReadOnlyList<string>? EarlierErrors = null);
}