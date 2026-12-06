using QMM.Core.SelfUpdate.Services;
using QMM.Core.Settings.Models;
using QMM.Core.Versioning.Services;

namespace QMM.Tests.Unit.SelfUpdate.WhenChoosingTheUpdateChannel;

public class ForReleaseKinds
{
    private readonly UpdateChannelPolicy _policy = new(new SemanticVersionComparer());

    [Test]
    [Arguments(QmmUpdateChannel.Stable, "v1.2.3", true)]
    [Arguments(QmmUpdateChannel.Stable, "v1.2.4-rc.1", false)]
    [Arguments(QmmUpdateChannel.Stable, "v1.2.4-dev.3", false)]
    [Arguments(QmmUpdateChannel.ReleaseCandidate, "v1.2.3", true)]
    [Arguments(QmmUpdateChannel.ReleaseCandidate, "v1.2.4-rc.1", true)]
    [Arguments(QmmUpdateChannel.ReleaseCandidate, "v1.2.4-dev.3", false)]
    [Arguments(QmmUpdateChannel.Developer, "1.2.3", true)]
    [Arguments(QmmUpdateChannel.Developer, "1.2.4-rc.1", false)]
    [Arguments(QmmUpdateChannel.Developer, "1.2.4-dev.3", true)]
    [Arguments(QmmUpdateChannel.Developer, "1.2.4-dev.3+abc", true)]
    public async Task EachChannel_OffersItsKinds(QmmUpdateChannel channel, string version, bool offered)
    {
        await Assert.That(_policy.Offers(channel, version)).IsEqualTo(offered);
    }

    [Test]
    [Arguments("0.0.1-dryrun.5")]
    [Arguments("1.2.4-beta.1")]
    [Arguments("latest")]
    public async Task OtherPreReleasesAndNonVersions_AreNeverOffered(string version)
    {
        foreach (var channel in Enum.GetValues<QmmUpdateChannel>())
        {
            await Assert.That(_policy.Offers(channel, version)).IsFalse();
        }
    }

    [Test]
    [Arguments(QmmUpdateChannel.Stable, "1.2.3", QmmUpdateChannel.Stable)]
    [Arguments(QmmUpdateChannel.Developer, "1.2.3", QmmUpdateChannel.Developer)]
    [Arguments(QmmUpdateChannel.Stable, "1.2.4-rc.2", QmmUpdateChannel.ReleaseCandidate)]
    [Arguments(QmmUpdateChannel.Developer, "1.2.4-rc.2", QmmUpdateChannel.Developer)]
    [Arguments(QmmUpdateChannel.Stable, "1.2.4-dev.7", QmmUpdateChannel.Developer)]
    [Arguments(QmmUpdateChannel.ReleaseCandidate, "1.2.4-dev.7", QmmUpdateChannel.Developer)]
    [Arguments(QmmUpdateChannel.Stable, "0.0.1-dryrun.5", QmmUpdateChannel.Developer)]
    public async Task TheSetting_IsWidenedToTheRunningCopysKind(QmmUpdateChannel setting, string running, QmmUpdateChannel expected)
    {
        await Assert.That(_policy.Resolve(setting, running)).IsEqualTo(expected);
    }
}