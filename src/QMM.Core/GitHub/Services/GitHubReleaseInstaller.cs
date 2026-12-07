using System.Globalization;
using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Exceptions;
using QMM.Core.GitHub.Models;
using QMM.Core.Import.Abstractions;
using QMM.Core.Import.Exceptions;
using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubReleaseInstaller" />: the release from <see cref="IGitHubReleaseClient" />, the file from
/// <see cref="IGitHubTargetChooser" /> (asking only when the remembered pattern doesn't pick one), the download into a staging folder, <see cref="IImportPreparer" /> for safe extraction and mod
/// discovery, then <see cref="IModInstaller" /> for each chosen mod (on a first install) or each mod of the update
/// group (one download per asset pattern of the group's mods). Both staging folders are deleted whatever happens.
/// </summary>
public sealed class GitHubReleaseInstaller : IGitHubReleaseInstaller
{
    /// <summary>
    /// The error of a source archive without <c>modmanifest.json</c> (spec "From GitHub", Pick the asset).
    /// </summary>
    public const string NeedsBuildingReason =
        "The repository's source archive has no modmanifest.json. Most mod repositories hold source code that needs "
        + "building; this only works when the repository contains a built mod (a modmanifest.json next to the DLLs).";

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
    private readonly IGitHubTargetChooser _chooser;
    private readonly IGitHubChoices _choices;
    private readonly IGitHubDownloader _downloader;
    private readonly IStagingArea _staging;
    private readonly IImportPreparer _preparer;
    private readonly IModInstaller _installer;
    private readonly IFileSystem _fileSystem;
    private readonly StringComparison _folderComparison;
    private readonly ILogger<GitHubReleaseInstaller> _logger;

    public GitHubReleaseInstaller(
        IGitHubReleaseClient client,
        IGitHubTargetChooser chooser,
        IGitHubChoices choices,
        IGitHubDownloader downloader,
        IStagingArea staging,
        IImportPreparer preparer,
        IModInstaller installer,
        IFileSystem fileSystem,
        IAppDataLocation location,
        ILogger<GitHubReleaseInstaller> logger)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(chooser);
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentNullException.ThrowIfNull(downloader);
        ArgumentNullException.ThrowIfNull(staging);
        ArgumentNullException.ThrowIfNull(preparer);
        ArgumentNullException.ThrowIfNull(installer);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(logger);
        _client = client;
        _chooser = chooser;
        _choices = choices;
        _downloader = downloader;
        _staging = staging;
        _preparer = preparer;
        _installer = installer;
        _fileSystem = fileSystem;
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

    private static string NameOf(GitHubModSource source) => $"{source.Owner}/{source.Repo}";

    // UpdateGroupAsync reads the release with the first mod's source, so every mod must share its repository and
    // pre-release option (ModUpdater groups by ReleaseKey), and none may be pinned (pinned mods are never updated).
    private static bool IsOneUpdateGroup(IReadOnlyList<InstalledMod> mods)
    {
        var key = ((GitHubModSource)mods[0].Source).ReleaseKey;
        return mods.All(mod => mod.Source is GitHubModSource { Pinned: false } source
            && string.Equals(source.ReleaseKey, key, StringComparison.OrdinalIgnoreCase));
    }

    // A first install: the release, its file, then the mods the user picks.
    private async Task<GitHubInstallOutcome> InstallReleaseAsync(
        GitHubModSource source,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var name = NameOf(source);
        var lookup = await ReadReleaseAsync(name, source, progress, cancellationToken).ConfigureAwait(false);
        return !lookup.IsSuccess
            ? GitHubInstallOutcome.Failed(lookup.Error.Message)
            : await DownloadAndInstallAsync(
                name,
                source,
                lookup.Release,
                null,
                (recorded, package) => InstallChosenModsAsync(name, recorded, package, progress, cancellationToken),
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
        var name = NameOf(source);
        var lookup = await ReadReleaseAsync(name, source, progress, cancellationToken).ConfigureAwait(false);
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
            var outcome = await DownloadAndInstallAsync(
                name,
                (GitHubModSource)group[0].Source,
                release,
                several ? titles : null,
                (recorded, package) => mods.Count == 1 && package.Roots.Count == 1
                    ? InstallOnlyModAsync(name, recorded, mods[0], package.Roots[0], progress, cancellationToken)
                    : InstallGroupAsync(name, recorded, group, package, several, progress, cancellationToken),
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
        List<string> updated = [.. outcomes.SelectMany(part => part.Outcome.UpdatedTitles ?? [])];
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
        string name,
        GitHubModSource source,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        progress?.Report($"Reading the release of {name}");
        return await _client.GetReleaseAsync(
            source.Owner,
            source.Repo,
            source.Pinned ? source.Tag : null,
            source.IncludePrerelease,
            cancellationToken).ConfigureAwait(false);
    }

    // The file that the source's asset pattern picks (asking only when it picks none), downloaded and extracted;
    // failures before the install start with failureLabel when one is given (one of several files of an update).
    private async Task<GitHubInstallOutcome> DownloadAndInstallAsync(
        string name,
        GitHubModSource source,
        GitHubRelease release,
        string? failureLabel,
        Func<GitHubModSource, ImportPackage, Task<GitHubInstallOutcome>> installMods,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var choice = await _chooser.ChooseAsync(name, source.Repo, release, source.AssetPattern).ConfigureAwait(false);
        if (!choice.IsChosen)
        {
            return GitHubInstallOutcome.Cancelled(release.TagName);
        }

        var target = choice.Target;
        string Labelled(string error) => failureLabel is null ? error : $"{failureLabel}: {error}";

        var downloadFolder = _staging.CreateFolder();
        ImportPackage package;
        try
        {
            var file = _fileSystem.Path.Combine(downloadFolder, target.FileName);
            await _downloader.DownloadAsync(target.Url, file, new DownloadProgress(progress, $"{name} {release.TagName}"), cancellationToken).ConfigureAwait(false);
            progress?.Report($"Extracting {target.FileName}");
            package = await _preparer.PrepareArchiveAsync(file, cancellationToken).ConfigureAwait(false);
        }
        catch (GitHubDownloadException exception)
        {
            _logger.LogError(exception, "Couldn't download {Repository} {Tag}", name, release.TagName);
            return GitHubInstallOutcome.Failed(Labelled(exception.Message), release.TagName);
        }
        catch (ModImportException exception)
        {
            _logger.LogError(exception, "Couldn't extract {Repository} {Tag}", name, release.TagName);
            var noManifest = exception.Reason == ModImportFailure.NoManifest;
            return GitHubInstallOutcome.Failed(
                Labelled(target.IsZipball && noManifest ? NeedsBuildingReason : exception.Message),
                release.TagName);
        }
        finally
        {
            await _staging.DeleteFolderAsync(downloadFolder).ConfigureAwait(false);
        }

        try
        {
            var recorded = source with
            {
                AssetPattern = target.AssetPattern,
                Tag = release.TagName,
                PublishedAt = release.PublishedAt,
            };
            return await installMods(recorded, package).ConfigureAwait(false);
        }
        finally
        {
            await _staging.DeleteFolderAsync(package.StagingFolder).ConfigureAwait(false);
        }
    }

    // A first install: the mods the user picks (the picker returns the only mod of a release without asking).
    private async Task<GitHubInstallOutcome> InstallChosenModsAsync(
        string name,
        GitHubModSource recorded,
        ImportPackage package,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var selected = await _choices.SelectModsAsync(package).ConfigureAwait(false);
        var isOnlyModOfRelease = package.Roots.Count == 1;
        return selected.Count == 0
            ? GitHubInstallOutcome.Cancelled(recorded.Tag)
            : await InstallRootsAsync(
                name,
                recorded.Tag,
                [.. selected.Select(root => new PlannedMod(LabelOf(root), new GitHubReleaseModSource(root.Path, recorded, isOnlyModOfRelease, _folderComparison), null, []))],
                false,
                [],
                progress,
                cancellationToken).ConfigureAwait(false);
    }

    // An update group of one mod whose release holds one mod: it goes into that mod's own folder whatever the root's
    // UniqueModName (a renamed mod keeps updating in place), never into another folder of the repository.
    private Task<GitHubInstallOutcome> InstallOnlyModAsync(
        string name,
        GitHubModSource recorded,
        InstalledMod mod,
        FoundModRoot root,
        IProgress<string>? progress,
        CancellationToken cancellationToken) =>
        InstallRootsAsync(
            name,
            recorded.Tag,
            [new PlannedMod(LabelOf(root), new GitHubReleaseModSource(root.Path, recorded, true, _folderComparison, mod.Folder), mod.DisplayTitle(), [])],
            false,
            [],
            progress,
            cancellationToken);

    // An update of several mods of a group, or of one mod from a mod pack: the package's mods that match a mod of the
    // group by UniqueModName. Roots of other groups and mods never installed are left out; each mod goes into its own
    // recorded folder (TrackedFolder, so a folder the user renamed updates in place and another copy's folder is never
    // used) and keeps its own source, with the installed release's tag and date and the asset pattern of the file it
    // came from.
    private Task<GitHubInstallOutcome> InstallGroupAsync(
        string name,
        GitHubModSource recorded,
        List<InstalledMod> mods,
        ImportPackage package,
        bool labelErrors,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var plan = new List<PlannedMod>();
        var missing = new List<string>();
        var planned = new Dictionary<string, List<InstalledMod>>(StringComparer.Ordinal);
        foreach (var mod in mods)
        {
            if (mod.UniqueModName is not { } uniqueModName)
            {
                missing.Add($"{mod.DisplayTitle()}: {UnreadableManifestReason}");
                continue;
            }

            var root = package.Roots.FirstOrDefault(candidate => string.Equals(candidate.UniqueModName, uniqueModName, StringComparison.Ordinal));
            if (root is null)
            {
                missing.Add($"{mod.DisplayTitle()}: {NoLongerInReleaseReason}");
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
            plan.Add(new PlannedMod(
                LabelOf(root),
                new GitHubReleaseModSource(
                    root.Path,
                    own with
                    {
                        AssetPattern = recorded.AssetPattern,
                        Tag = recorded.Tag,
                        PublishedAt = recorded.PublishedAt,
                    },
                    false,
                    _folderComparison,
                    mod.Folder),
                mod.DisplayTitle(),
                otherCopies));
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            var left = package.Roots.Where(root => root.UniqueModName is null || !planned.ContainsKey(root.UniqueModName))
                .Select(LabelOf)
                .ToList();
            if (left.Count > 0)
            {
                _logger.LogDebug("Updating {Repository} {Tag} leaves out mods of no installed copy in this group: {Mods}", name, recorded.Tag, left);
            }
        }

        foreach (var error in missing)
        {
            _logger.LogWarning("Couldn't update a mod from {Repository} {Tag}: {Error}", name, recorded.Tag, error);
        }

        return InstallRootsAsync(name, recorded.Tag, plan, labelErrors, missing, progress, cancellationToken);
    }

    private static string LabelOf(FoundModRoot root) => root.UniqueModName ?? root.RelativePath;

    // The planned mods one by one. On an update, a mod whose duplicate check is cancelled while another installs is
    // named in a warning, and only the mods installed count as updated.
    private async Task<GitHubInstallOutcome> InstallRootsAsync(
        string name,
        string tag,
        List<PlannedMod> plan,
        bool labelErrors,
        List<string> earlierErrors,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var installed = new List<string>();
        var updated = new List<string>();
        var cancelled = new List<string>();
        var warnings = new List<string>();
        var errors = new List<string>(earlierErrors);
        var labelled = labelErrors || plan.Count + earlierErrors.Count > 1;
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

        IReadOnlyList<string>? updatedTitles = updated.Count > 0 ? updated : null;
        if (errors.Count > 0)
        {
            return new GitHubInstallOutcome(InstallOutcomeStatus.Failed, installed, string.Join(" ", errors), warnings, tag, updatedTitles);
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Installed {Repository} {Tag}: {Mods}", name, tag, installed);
        }

        return new GitHubInstallOutcome(InstallOutcomeStatus.Installed, installed, null, warnings, tag, updatedTitles);
    }

    /// <summary>
    /// One mod to install from the package: its label for progress and errors, its source for the installer, on an
    /// update the title of the group's mod it updates (<see langword="null" /> on a first install), and the other
    /// installed copies of that mod in the group, which it doesn't update.
    /// </summary>
    private sealed record PlannedMod(string Label, GitHubReleaseModSource Mod, string? Title, IReadOnlyList<InstalledMod> OtherCopies);

    /// <summary>
    /// Turns byte counts into "Downloading owner/repo tag: 40 %" steps, reported only when the percentage changes.
    /// </summary>
    private sealed class DownloadProgress : IProgress<GitHubDownloadProgress>
    {
        private long _last = -1;

        private readonly IProgress<string>? _progress;
        private readonly string _label;

        public DownloadProgress(IProgress<string>? progress, string label)
        {
            ArgumentNullException.ThrowIfNull(label);
            _progress = progress;
            _label = label;
        }

        public void Report(GitHubDownloadProgress value)
        {
            if (_progress is null)
            {
                return;
            }

            if (value.Total is not > 0)
            {
                if (_last < 0)
                {
                    _last = 0;
                    _progress.Report($"Downloading {_label}");
                }

                return;
            }

            var percent = value.Received * 100 / value.Total.Value;
            if (percent != _last)
            {
                _last = percent;
                _progress.Report(string.Create(CultureInfo.InvariantCulture, $"Downloading {_label}: {percent} %"));
            }
        }
    }
}