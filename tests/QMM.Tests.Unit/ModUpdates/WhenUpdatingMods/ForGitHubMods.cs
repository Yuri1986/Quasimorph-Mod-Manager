using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.ModUpdates.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenUpdatingMods;

public class ForGitHubMods
{
    private readonly LibraryFixture _fixture = new();
    private readonly IGitHubReleaseInstaller _gitHub = Substitute.For<IGitHubReleaseInstaller>();
    private readonly FakeLogger<ModUpdater> _log = new();
    private readonly ModUpdater _updater;

    public ForGitHubMods()
    {
        _updater = new ModUpdater(
            [
                new WorkshopModUpdater(
                    Substitute.For<IWorkshopApiClient>(),
                    new WorkshopInstallPlanner(),
                    Substitute.For<IWorkshopItemsInstaller>(),
                    NullLogger<WorkshopModUpdater>.Instance),
                new GitHubModUpdater(_gitHub),
            ],
            _log);
        _gitHub.UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns(new GitHubInstallOutcome(InstallOutcomeStatus.Installed, ["Mod"], null, ["a warning"], "v2", []));
    }

    private InstalledMod Mod(string folder, string repo, bool pinned = false) =>
        _fixture.Mod(folder, folder, new GitHubModSource("owner", repo, "*.zip", "v1", null, false, pinned));

    [Test]
    public async Task EachRepository_IsUpdatedOnce_WithItsInstalledMods()
    {
        var first = Mod("ModA", "Pack");

        var pack = Mod("ModB", "Pack");

        var result = await _updater.UpdateAsync([first, pack, Mod("Other", "Other")]);

        await Assert.That(result.Updated).IsEquivalentTo(["ModA, ModB", "Other"]);
        await Assert.That(result.Warnings).IsEquivalentTo(["a warning", "a warning"]);
        await _gitHub.Received(1).UpdateAsync(Arg.Is<IReadOnlyList<InstalledMod>>(group => group.SequenceEqual(new[] { first, pack })), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>());
        await _gitHub.Received(2).UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task APartlyUpdatedRepository_CountsOnlyTheModsTheInstallerUpdated()
    {
        _gitHub.UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns(new GitHubInstallOutcome(
                InstallOutcomeStatus.Installed, ["ModB"], null, ["ModA: not updated (cancelled)."], "v2", ["ModB"]));

        var result = await _updater.UpdateAsync([Mod("ModA", "Pack"), Mod("ModB", "Pack")]);

        await Assert.That(result.Updated).IsEquivalentTo(["ModB"]);
        await Assert.That(result.Warnings).IsEquivalentTo(["ModA: not updated (cancelled)."]);
    }

    [Test]
    public async Task APinnedMod_IsSkipped()
    {
        var result = await _updater.UpdateAsync([Mod("Pinned", "Pinned", pinned: true)]);

        await Assert.That(result.Updated).IsEmpty();
        await _gitHub.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default);
    }

    [Test]
    public async Task AFailedRelease_IsReportedWithItsReason()
    {
        _gitHub.UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns(GitHubInstallOutcome.Failed("GitHub rate limit reached, try again after 14:05."));

        var result = await _updater.UpdateAsync([Mod("ModA", "Repo")]);

        await Assert.That(result.Failures.Single().Error).IsEqualTo("GitHub rate limit reached, try again after 14:05.");
    }

    [Test]
    public async Task AFailedRelease_IsNotLoggedAgain_AsTheInstallerLoggedIt()
    {
        _gitHub.UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns(GitHubInstallOutcome.Failed("No asset matched."));

        await _updater.UpdateAsync([Mod("ModA", "Pack")]);

        await Assert.That(_log.Collector.GetSnapshot().Where(record => record.Level >= LogLevel.Warning)).IsEmpty();
    }

    [Test]
    public async Task EachRepository_IsReportedOnce_ThroughItsStages()
    {
        var items = new RecordingItemProgress();

        await _updater.UpdateAsync([Mod("ModA", "Pack"), Mod("ModB", "Pack")], items: items);

        await Assert.That(items.StagesOf("github:owner/Pack"))
            .IsEquivalentTo([ModUpdateItemStage.Waiting, ModUpdateItemStage.Downloading, ModUpdateItemStage.Updated]);
        await Assert.That(items.Reports.Select(report => report.Title).Distinct()).IsEquivalentTo(["ModA, ModB"]);
        await Assert.That(items.Reports.All(report => report.Kind == ModUpdateItemKind.GitHub)).IsTrue();
    }

    [Test]
    public async Task AFailedRelease_IsReportedFailed()
    {
        _gitHub.UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns(GitHubInstallOutcome.Failed("No asset matched."));
        var items = new RecordingItemProgress();

        await _updater.UpdateAsync([Mod("ModA", "Repo")], items: items);

        await Assert.That(items.Reports[^1].Stage).IsEqualTo(ModUpdateItemStage.Failed);
        await Assert.That(items.Reports[^1].Error).IsEqualTo("No asset matched.");
    }

    [Test]
    public async Task APartlyFailedRepository_IsFailed_AndStillCountsTheModsTheInstallerUpdated()
    {
        _gitHub.UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns(new GitHubInstallOutcome(
                InstallOutcomeStatus.Failed,
                ["ModB"],
                "ModA: the release no longer contains this mod.",
                [],
                "v2",
                ["ModB"]));
        var items = new RecordingItemProgress();

        var result = await _updater.UpdateAsync([Mod("ModA", "Pack"), Mod("ModB", "Pack")], items: items);

        await Assert.That(result.Updated).IsEquivalentTo(["ModB"]);
        await Assert.That(result.Failures.Single().Error).IsEqualTo("ModA: the release no longer contains this mod.");
        await Assert.That(items.Reports[^1].Stage).IsEqualTo(ModUpdateItemStage.Failed);
    }

    [Test]
    public async Task OneRepositoryWithAndWithoutPreReleases_IsInstalledOncePerChoice_LikeTheCheckGroupsIt()
    {
        var stable = Mod("ModA", "Pack");
        var preview = _fixture.Mod("ModB", "ModB", new GitHubModSource("owner", "Pack", "*.zip", "v1", null, true));
        var items = new RecordingItemProgress();

        var result = await _updater.UpdateAsync([stable, preview], items: items);

        await Assert.That(result.Updated).IsEquivalentTo(["ModA", "ModB"]);
        await _gitHub.Received(1).UpdateAsync(Arg.Is<IReadOnlyList<InstalledMod>>(group => group.Single() == stable), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>());
        await _gitHub.Received(1).UpdateAsync(Arg.Is<IReadOnlyList<InstalledMod>>(group => group.Single() == preview), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>());
        await Assert.That(items.StagesOf("github:owner/Pack")[^1]).IsEqualTo(ModUpdateItemStage.Updated);
        await Assert.That(items.StagesOf("github:owner/Pack/prerelease")[^1]).IsEqualTo(ModUpdateItemStage.Updated);
    }
}