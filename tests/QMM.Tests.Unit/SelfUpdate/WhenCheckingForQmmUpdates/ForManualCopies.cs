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
    public async Task TheStableChannel_AsksForGitHubsLatestRelease()
    {
        Newest(Release("v0.1.0"));

        await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Releases.Received(1).GetReleaseAsync("Yuri1986", "Quasimorph-Mod-Manager", null, false, Arg.Any<CancellationToken>());
        await Releases.DidNotReceiveWithAnyArgs().ListReleasesAsync(default!, default!, default, default);
    }

    [Test]
    [Arguments(QmmUpdateChannel.ReleaseCandidate, "0.2.0-rc.2")]
    [Arguments(QmmUpdateChannel.Developer, "0.2.0-dev.9")]
    public async Task TheOtherChannels_OfferTheHighestReleaseOfTheirKinds(QmmUpdateChannel channel, string expected)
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
    public async Task TheDeveloperChannel_IsOfferedAStableReleaseAboveItsBuilds()
    {
        Listed(Release("v0.2.0"), Release("v0.2.0-rc.1"), Release("v0.2.0-dev.4"));

        var result = await Service.CheckAsync(QmmUpdateChannel.Developer);

        await Assert.That(result.Offer!.NewVersion).IsEqualTo("0.2.0");
    }

    [Test]
    public async Task AChannelWithAnOlderStableReleaseOnly_IsUpToDate()
    {
        Listed(Release("v0.2.0-dev.1"), Release("v0.0.9"));

        var result = await Service.CheckAsync(QmmUpdateChannel.ReleaseCandidate);

        await Assert.That(result.IsFailed).IsFalse();
        await Assert.That(result.Offer).IsNull();
        await Assert.That(result.Status).IsEqualTo(SelfUpdateCheckStatus.UpToDate);
    }

    [Test]
    public async Task AChannelWithoutReleases_SaysSo_AndIsNoFailure()
    {
        // Only developer builds are published, and the release-candidate channel never offers them.
        Listed(Release("v0.2.0-dev.2"), Release("v0.2.0-dev.1"));

        var result = await Service.CheckAsync(QmmUpdateChannel.ReleaseCandidate);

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
        Releases.GetReleaseAsync(default!, default!, default, default, default)
            .ReturnsForAnyArgs(GitHubReleaseLookup.Failed(new GitHubApiError(
                GitHubApiErrorKind.RateLimited,
                "GitHub rate limit reached, try again after 14:05.")));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.IsFailed).IsTrue();
        await Assert.That(result.Error).IsEqualTo("GitHub rate limit reached, try again after 14:05.");
        await Assert.That(result.Offer).IsNull();
    }

    [Test]
    public async Task NoStableReleaseYet_SaysSo_AndIsNoFailure()
    {
        // GitHub answers 404 for /releases/latest while only pre-releases (or nothing) are published.
        Releases.GetReleaseAsync(default!, default!, default, default, default)
            .ReturnsForAnyArgs(GitHubReleaseLookup.Failed(new GitHubApiError(GitHubApiErrorKind.NotFound, "No release.")));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.IsFailed).IsFalse();
        await Assert.That(result.Offer).IsNull();
        await Assert.That(result.Status).IsEqualTo(SelfUpdateCheckStatus.NoReleaseOnChannel);
    }

    [Test]
    public async Task ATagThatIsNoVersion_IsAFailedCheck()
    {
        Newest(Release("latest"));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.IsFailed).IsTrue();
        await Assert.That(result.Error).Contains("\"latest\"");
    }
}