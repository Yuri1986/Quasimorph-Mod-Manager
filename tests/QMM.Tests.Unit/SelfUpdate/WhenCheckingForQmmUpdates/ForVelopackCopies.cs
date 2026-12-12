using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.GitHub.Models;
using QMM.Core.SelfUpdate.Models;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.GitHub.Services;

namespace QMM.Tests.Unit.SelfUpdate.WhenCheckingForQmmUpdates;

public class ForVelopackCopies : VelopackTestBase
{
    [Test]
    public async Task ANewerPackage_IsOffered_InPlace()
    {
        Offers(Update("0.1.1", notes: "Fixed the queue."));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.Offer).IsNotNull();
        await Assert.That(result.Offer!.CurrentVersion).IsEqualTo("0.1.0");
        await Assert.That(result.Offer.NewVersion).IsEqualTo("0.1.1");
        await Assert.That(result.Offer.ReleaseNotes).IsEqualTo("Fixed the queue.");
        await Assert.That(result.Offer.ReleasePage.AbsoluteUri)
            .IsEqualTo("https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases/tag/v0.1.1");
        await Assert.That(result.Offer.UpdatesInPlace).IsTrue();
    }

    [Test]
    public async Task APackageWithoutNotes_TakesThemFromTheGitHubRelease()
    {
        Offers(Update("0.1.1", notes: null));
        Releases.GetReleaseAsync("Yuri1986", "Quasimorph-Mod-Manager", "v0.1.1", Arg.Any<GitHubReleaseChannel>(), Arg.Any<CancellationToken>())
            .Returns(GitHubReleaseLookup.Found(new GitHubReleaseBuilder().Tag("v0.1.1").Build() with { Body = "Generated notes." }));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.Offer!.ReleaseNotes).IsEqualTo("Generated notes.");
    }

    [Test]
    public async Task APackageWithNotes_DoesNotAskGitHub()
    {
        Offers(Update("0.1.1", notes: "Packed notes."));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.Offer!.ReleaseNotes).IsEqualTo("Packed notes.");
        await Releases.DidNotReceiveWithAnyArgs().GetReleaseAsync(default!, default!, default, default, default);
    }

    [Test]
    public async Task NotesGitHubCantGive_LeaveTheOfferWithoutNotes()
    {
        Offers(Update("0.1.1", notes: null));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.IsFailed).IsFalse();
        await Assert.That(result.Offer!.NewVersion).IsEqualTo("0.1.1");
        await Assert.That(result.Offer.ReleaseNotes).IsNull();
    }

    [Test]
    public async Task NoPackage_IsUpToDate()
    {
        Offers(null);

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.IsFailed).IsFalse();
        await Assert.That(result.Offer).IsNull();
        await Assert.That(result.Status).IsEqualTo(SelfUpdateCheckStatus.UpToDate);
    }

    [Test]
    public async Task AChannelWithoutReleases_SaysSo_AndIsNoFailure()
    {
        ChannelIsEmpty();

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.IsFailed).IsFalse();
        await Assert.That(result.Offer).IsNull();
        await Assert.That(result.Status).IsEqualTo(SelfUpdateCheckStatus.NoReleaseOnChannel);
        await Assert.That(result.CurrentVersion).IsEqualTo("0.1.0");
    }

    [Test]
    public async Task ADowngrade_IsNeverOffered()
    {
        // Turning pre-releases off while on a beta must not go back to the older stable release (spec, Pre-releases).
        Offers(Update("0.0.9", downgrade: true));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.Offer).IsNull();
        await Assert.That(result.Status).IsEqualTo(SelfUpdateCheckStatus.UpToDate);
    }

    [Test]
    [Arguments(QmmUpdateChannel.Stable)]
    [Arguments(QmmUpdateChannel.ReleaseCandidate)]
    [Arguments(QmmUpdateChannel.Developer)]
    public async Task TheChannel_IsPassedToVelopack(QmmUpdateChannel channel)
    {
        Offers(null);

        await Service.CheckAsync(channel);

        await Manager.Received(1).CheckForUpdatesAsync(channel);
    }

    [Test]
    public async Task ANetworkError_IsAFailedCheck()
    {
        Manager.CheckForUpdatesAsync(Arg.Any<QmmUpdateChannel>()).ThrowsAsync(new HttpRequestException("No such host is known."));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.IsFailed).IsTrue();
        await Assert.That(result.Error).IsEqualTo("Couldn't reach GitHub: No such host is known.");
    }

    [Test]
    public async Task ARateLimit_IsAFailedCheck()
    {
        Manager.CheckForUpdatesAsync(Arg.Any<QmmUpdateChannel>())
            .ThrowsAsync(new HttpRequestException("Forbidden", null, System.Net.HttpStatusCode.Forbidden));

        var result = await Service.CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.IsFailed).IsTrue();
        await Assert.That(result.Error).Contains("rate limit");
    }
}