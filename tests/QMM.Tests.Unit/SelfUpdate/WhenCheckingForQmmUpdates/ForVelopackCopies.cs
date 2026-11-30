using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace QMM.Tests.Unit.SelfUpdate.WhenCheckingForQmmUpdates;

public class ForVelopackCopies : VelopackTestBase
{
    [Test]
    public async Task ANewerPackage_IsOffered_InPlace()
    {
        Offers(Update("0.1.1", notes: "Fixed the queue."));

        var result = await Service.CheckAsync(includePrereleases: false);

        await Assert.That(result.Offer).IsNotNull();
        await Assert.That(result.Offer!.CurrentVersion).IsEqualTo("0.1.0");
        await Assert.That(result.Offer.NewVersion).IsEqualTo("0.1.1");
        await Assert.That(result.Offer.ReleaseNotes).IsEqualTo("Fixed the queue.");
        await Assert.That(result.Offer.ReleasePage.AbsoluteUri)
            .IsEqualTo("https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases/tag/v0.1.1");
        await Assert.That(result.Offer.UpdatesInPlace).IsTrue();
    }

    [Test]
    public async Task NoPackage_IsUpToDate()
    {
        Offers(null);

        var result = await Service.CheckAsync(includePrereleases: false);

        await Assert.That(result.IsFailed).IsFalse();
        await Assert.That(result.Offer).IsNull();
    }

    [Test]
    public async Task ADowngrade_IsNeverOffered()
    {
        // Turning pre-releases off while on a beta must not go back to the older stable release (spec, Pre-releases).
        Offers(Update("0.0.9", downgrade: true));

        var result = await Service.CheckAsync(includePrereleases: false);

        await Assert.That(result.Offer).IsNull();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThePreReleaseSetting_IsTheGitHubSourceSwitch(bool includePrereleases)
    {
        Offers(null);

        await Service.CheckAsync(includePrereleases);

        await Manager.Received(1).CheckForUpdatesAsync(includePrereleases);
    }

    [Test]
    public async Task ANetworkError_IsAFailedCheck()
    {
        Manager.CheckForUpdatesAsync(Arg.Any<bool>()).ThrowsAsync(new HttpRequestException("No such host is known."));

        var result = await Service.CheckAsync(includePrereleases: false);

        await Assert.That(result.IsFailed).IsTrue();
        await Assert.That(result.Error).IsEqualTo("Couldn't reach GitHub: No such host is known.");
    }

    [Test]
    public async Task ARateLimit_IsAFailedCheck()
    {
        Manager.CheckForUpdatesAsync(Arg.Any<bool>())
            .ThrowsAsync(new HttpRequestException("Forbidden", null, System.Net.HttpStatusCode.Forbidden));

        var result = await Service.CheckAsync(includePrereleases: false);

        await Assert.That(result.IsFailed).IsTrue();
        await Assert.That(result.Error).Contains("rate limit");
    }
}