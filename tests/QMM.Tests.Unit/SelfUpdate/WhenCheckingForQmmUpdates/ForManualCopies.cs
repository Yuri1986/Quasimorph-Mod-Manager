using NSubstitute;

using QMM.Core.GitHub.Models;

namespace QMM.Tests.Unit.SelfUpdate.WhenCheckingForQmmUpdates;

public class ForManualCopies : NotifyOnlyTestBase
{
    [Test]
    public async Task ANewerRelease_IsOffered_WithItsNotesAndPage()
    {
        Newest(Release("v0.1.1", "Fixed the queue."));

        var result = await Service.CheckAsync(includePrereleases: false);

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

        var result = await Service.CheckAsync(includePrereleases: false);

        await Assert.That(result.IsFailed).IsFalse();
        await Assert.That(result.Offer).IsNull();
        await Assert.That(result.CurrentVersion).IsEqualTo("0.1.0");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThePreReleaseSetting_IsPassedToGitHub(bool includePrereleases)
    {
        Newest(Release("v0.1.0"));

        await Service.CheckAsync(includePrereleases);

        await Releases.Received(1).GetReleaseAsync("Yuri1986", "Quasimorph-Mod-Manager", null, includePrereleases, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task EmptyNotes_AreNoNotes()
    {
        Newest(Release("v0.2.0", "  "));

        var result = await Service.CheckAsync(includePrereleases: false);

        await Assert.That(result.Offer!.ReleaseNotes).IsNull();
    }

    [Test]
    public async Task ARateLimit_IsAFailedCheck()
    {
        Releases.GetReleaseAsync(default!, default!, default, default, default)
            .ReturnsForAnyArgs(GitHubReleaseLookup.Failed(new GitHubApiError(
                GitHubApiErrorKind.RateLimited,
                "GitHub rate limit reached, try again after 14:05.")));

        var result = await Service.CheckAsync(includePrereleases: false);

        await Assert.That(result.IsFailed).IsTrue();
        await Assert.That(result.Error).IsEqualTo("GitHub rate limit reached, try again after 14:05.");
        await Assert.That(result.Offer).IsNull();
    }

    [Test]
    public async Task NoPublishedReleaseYet_IsUpToDate()
    {
        // GitHub answers 404 for /releases/latest while only pre-releases (or nothing) are published.
        Releases.GetReleaseAsync(default!, default!, default, default, default)
            .ReturnsForAnyArgs(GitHubReleaseLookup.Failed(new GitHubApiError(GitHubApiErrorKind.NotFound, "No release.")));

        var result = await Service.CheckAsync(includePrereleases: false);

        await Assert.That(result.IsFailed).IsFalse();
        await Assert.That(result.Offer).IsNull();
    }

    [Test]
    public async Task ATagThatIsNoVersion_IsAFailedCheck()
    {
        Newest(Release("latest"));

        var result = await Service.CheckAsync(includePrereleases: false);

        await Assert.That(result.IsFailed).IsTrue();
        await Assert.That(result.Error).Contains("\"latest\"");
    }
}