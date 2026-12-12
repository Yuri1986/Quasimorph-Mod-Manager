using NSubstitute;

using QMM.Core.GitHub.Models;
using QMM.Core.ModUpdates.Models;

namespace QMM.Tests.Unit.ModUpdates.WhenCheckingForUpdates;

public class ForGitHubMods : CheckerTestBase
{
    [Test]
    public async Task AcceptanceTestTwentyFive_ALaterReleaseWithANewTag_IsOffered()
    {
        Release("QM_SortToTabs", "v1.1", Baseline.AddDays(2));
        var mod = GitHubMod("QM_SortToTabs", "QM_SortToTabs");

        var result = await Checker.CheckAsync([mod]);

        var update = result.Updates.Single();
        await Assert.That(update.Mod).IsEqualTo(mod);
        await Assert.That(update.Remote.Tag).IsEqualTo("v1.1");
        await Assert.That(update.Remote.ChangeNotesUrl).IsEqualTo(new Uri("https://github.com/owner/QM_SortToTabs/releases/tag/v1.1"));
    }

    [Test]
    public async Task OnACaseSensitiveFileSystem_FoldersDifferingInCase_KeepTheirOwnVersions()
    {
        Release("Upper", "v2", Baseline.AddDays(2));
        Release("Lower", "v3", Baseline.AddDays(3));

        var result = await Checker.CheckAsync([GitHubMod("Mod", "Upper"), GitHubMod("mod", "Lower")]);

        await Assert.That(result.Versions["Mod"].Tag).IsEqualTo("v2");
        await Assert.That(result.Versions["mod"].Tag).IsEqualTo("v3");
        await Assert.That(result.Updates.Count).IsEqualTo(2);
    }

    [Test]
    public async Task AModPack_AsksForItsRepositoryOnce()
    {
        Release("Pack", "v2", Baseline.AddDays(2));

        var result = await Checker.CheckAsync([GitHubMod("ModA", "Pack"), GitHubMod("ModB", "Pack")]);

        await Assert.That(result.Updates.Count).IsEqualTo(2);
        await GitHub.Received(1).GetReleaseAsync("owner", "Pack", null, GitHubReleaseChannel.Stable, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AcceptanceTestTwentyEight_APinnedMod_IsNotChecked()
    {
        Release("Pinned", "v9", Baseline.AddDays(2));

        var result = await Checker.CheckAsync([GitHubMod("Pinned", "Pinned", pinned: true)]);

        await Assert.That(result.Updates).IsEmpty();
        await GitHub.DidNotReceiveWithAnyArgs().GetReleaseAsync(default!, default!, default, default, default);
    }

    [Test]
    public async Task ARepositoryWithoutARelease_IsReleaseMissing()
    {
        ReleaseError("Gone", GitHubApiErrorKind.NotFound, "owner/Gone has no release.");
        var mod = GitHubMod("Gone", "Gone");

        var result = await Checker.CheckAsync([mod]);

        await Assert.That(result.Versions[mod.Folder]).IsEqualTo(RemoteModVersion.ReleaseMissing);
        await Assert.That(result.Errors).IsEmpty();
    }

    [Test]
    public async Task ARateLimit_IsAnError_AndStopsAskingGitHub()
    {
        ReleaseError("First", GitHubApiErrorKind.RateLimited, "GitHub rate limit reached, try again after 14:05.");
        Release("Second", "v2", Baseline.AddDays(2));

        var result = await Checker.CheckAsync([GitHubMod("First", "First"), GitHubMod("Second", "Second")]);

        await Assert.That(result.Errors).IsEquivalentTo(["owner/First: GitHub rate limit reached, try again after 14:05."]);
        await Assert.That(result.Versions).IsEmpty();
        await GitHub.DidNotReceive().GetReleaseAsync("owner", "Second", null, GitHubReleaseChannel.Stable, Arg.Any<CancellationToken>());
        await RateLimitPrompt.DidNotReceiveWithAnyArgs().WaitForResetAsync(default, default);
    }

    [Test]
    public async Task ANetworkFailure_IsAnError_AndTheOtherRepositoriesAreStillChecked()
    {
        ReleaseError("First", GitHubApiErrorKind.Network, "Couldn't reach GitHub: offline");
        Release("Second", "v2", Baseline.AddDays(2));

        var result = await Checker.CheckAsync([GitHubMod("First", "First"), GitHubMod("Second", "Second")]);

        await Assert.That(result.Errors.Count).IsEqualTo(1);
        await Assert.That(result.Updates.Select(update => update.Mod.Folder)).IsEquivalentTo(["Second"]);
    }
}