using NSubstitute;

using QMM.Core.GitHub.Models;
using QMM.Core.SelfUpdate.Models;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.SelfUpdate.WhenCheckingForQmmUpdates;

public class ForManualCopies : NotifyOnlyTestBase
{
    [Test]
    public async Task ANewerRelease_IsOffered_WithItsNotesAndPage()
    {
        Newest(Release("v0.1.1", "Fixed the queue."));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.IsFailed).IsFalse();
        await Assert.That(result.Offer).IsNotNull();
        await Assert.That(result.Offer!.CurrentVersion).IsEqualTo("0.1.0");
        await Assert.That(result.Offer.NewVersion).IsEqualTo("0.1.1");
        await Assert.That(result.Offer.ReleaseNotes).IsEqualTo("Fixed the queue.");
        await Assert.That(result.Offer.ReleasePage.AbsoluteUri)
            .IsEqualTo("https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases/tag/v0.1.1");
        await Assert.That(result.Offer.UpdatesInPlace).IsFalse();
    }

    [Test]
    [Arguments("v0.1.0")]
    [Arguments("v0.0.9")]
    public async Task TheSameOrAnOlderRelease_IsUpToDate(string tag)
    {
        Newest(Release(tag));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.IsFailed).IsFalse();
        await Assert.That(result.Offer).IsNull();
        await Assert.That(result.CurrentVersion).IsEqualTo("0.1.0");
        await Assert.That(result.Status).IsEqualTo(SelfUpdateCheckStatus.UpToDate);
    }

    [Test]
    public async Task TheStableChannel_ListsTheReleases_ToFallBackWhenThereIsNoStableOne()
    {
        Newest(Release("v0.1.0"));

        await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Releases.Received(1).ListReleasesAsync("Yuri1986", "Quasimorph-Mod-Manager", 100, Arg.Any<CancellationToken>());
        await Releases.DidNotReceiveWithAnyArgs().GetReleaseAsync(default!, default!, default, default, default);
    }

    [Test]
    [Arguments(QmmUpdateChannel.Stable, "0.1.5")]
    [Arguments(QmmUpdateChannel.ReleaseCandidate, "0.2.0-rc.2")]
    [Arguments(QmmUpdateChannel.Developer, "0.2.0-rc.2")]
    public async Task EachChannel_OffersTheHighestVersionOfItsKinds(QmmUpdateChannel channel, string expected)
    {
        // Newest first, as GitHub lists them: the developer build is newer than the candidate, yet SemVer orders it lower.
        Listed(
            Release("v0.2.0-dev.9"),
            Release("v0.2.0-rc.2"),
            Release("v0.2.0-rc.1"),
            Release("v0.2.0-dev.3"),
            Release("v0.1.5"));

        var result = await Service.CheckAsync(channel);

        await Assert.That(result.Offer!.NewVersion).IsEqualTo(expected);
    }

    [Test]
    public async Task TheDeveloperChannel_IsOfferedAStableReleaseAboveTheBuilds()
    {
        Listed(Release("v0.2.0"), Release("v0.2.0-rc.1"), Release("v0.2.0-dev.4"));

        var result = await Service.CheckAsync(QmmUpdateChannel.Developer);

        await Assert.That(result.Offer!.NewVersion).IsEqualTo("0.2.0");
    }

    [Test]
    public async Task AnOlderStableRelease_IsUpToDate_AndNewerDeveloperBuildsDontCount()
    {
        Listed(Release("v0.2.0-dev.1"), Release("v0.0.9"));

        var result = await Service.CheckAsync(QmmUpdateChannel.ReleaseCandidate);

        await Assert.That(result.IsFailed).IsFalse();
        await Assert.That(result.Offer).IsNull();
        await Assert.That(result.Status).IsEqualTo(SelfUpdateCheckStatus.UpToDate);
    }

    [Test]
    [Arguments(QmmUpdateChannel.Stable)]
    [Arguments(QmmUpdateChannel.ReleaseCandidate)]
    public async Task WithOnlyDeveloperBuilds_TheNarrowerChannels_FallBackToTheNewestBuild(QmmUpdateChannel channel)
    {
        Listed(Release("v0.2.0-dev.2"), Release("v0.2.0-dev.1"));

        var result = await Service.CheckAsync(channel);

        await Assert.That(result.Offer!.NewVersion).IsEqualTo("0.2.0-dev.2");
    }

    [Test]
    public async Task WithoutStableReleases_TheStableChannel_FallsBackToTheNewestCandidate()
    {
        Listed(Release("v0.2.0-dev.7"), Release("v0.2.0-rc.2"), Release("v0.2.0-rc.1"), Release("v0.1.0-rc.3"));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.Offer!.NewVersion).IsEqualTo("0.2.0-rc.2");
    }

    [Test]
    public async Task NoReleaseOfAnyKnownKind_SaysSo_AndIsNoFailure()
    {
        Listed(Release("v0.2.0-beta.1"), Release("nightly"));

        var result = await Service.CheckAsync(QmmUpdateChannel.Developer);

        await Assert.That(result.IsFailed).IsFalse();
        await Assert.That(result.Offer).IsNull();
        await Assert.That(result.Status).IsEqualTo(SelfUpdateCheckStatus.NoReleaseOnChannel);
    }

    [Test]
    public async Task AFailedListing_IsAFailedCheck()
    {
        Releases.ListReleasesAsync(default!, default!, default, default)
            .ReturnsForAnyArgs(GitHubReleaseListLookup.Failed(new GitHubApiError(GitHubApiErrorKind.RateLimited, "Rate limit.")));

        var result = await Service.CheckAsync(QmmUpdateChannel.Developer);

        await Assert.That(result.IsFailed).IsTrue();
        await Assert.That(result.Error).IsEqualTo("Rate limit.");
    }

    [Test]
    public async Task EmptyNotes_AreNoNotes()
    {
        Newest(Release("v0.2.0", "  "));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.Offer!.ReleaseNotes).IsNull();
    }

    [Test]
    public async Task ARateLimit_IsAFailedCheck()
    {
        Releases.ListReleasesAsync(default!, default!, default, default)
            .ReturnsForAnyArgs(GitHubReleaseListLookup.Failed(new GitHubApiError(
                GitHubApiErrorKind.RateLimited,
                "GitHub rate limit reached, try again after 14:05.")));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.IsFailed).IsTrue();
        await Assert.That(result.Error).IsEqualTo("GitHub rate limit reached, try again after 14:05.");
        await Assert.That(result.Offer).IsNull();
    }

    [Test]
    public async Task NoPublishedReleaseYet_SaysSo_AndIsNoFailure()
    {
        Listed();

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.IsFailed).IsFalse();
        await Assert.That(result.Offer).IsNull();
        await Assert.That(result.Status).IsEqualTo(SelfUpdateCheckStatus.NoReleaseOnChannel);
    }
}