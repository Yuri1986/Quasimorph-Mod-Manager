using QMM.Core.SelfUpdate.Services;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.SelfUpdate.WhenChoosingTheUpdateChannel;

public class ForReleaseKinds
{
    private static readonly string[] AllKinds = ["v1.3.0-dev.2", "v1.3.0-rc.1", "v1.2.0", "v1.2.0-rc.2", "v1.2.0-dev.9"];
    private static readonly string[] NoStable = ["v1.3.0-dev.2", "v1.3.0-rc.1", "v1.2.0-dev.9"];
    private static readonly string[] OnlyDeveloper = ["v1.3.0-dev.2", "v1.2.0-dev.9"];

    private readonly UpdateChannelPolicy _policy = new();

    [Test]
    public async Task Stable_TakesOnlyStableReleases_WhenThereIsOne()
    {
        await Assert.That(_policy.Eligible(QmmUpdateChannel.Stable, AllKinds)).IsEquivalentTo(["v1.2.0"]);
    }

    [Test]
    public async Task Stable_FallsBackToReleaseCandidates_WithoutStableReleases()
    {
        await Assert.That(_policy.Eligible(QmmUpdateChannel.Stable, NoStable)).IsEquivalentTo(["v1.3.0-rc.1"]);
    }

    [Test]
    [Arguments(QmmUpdateChannel.Stable)]
    [Arguments(QmmUpdateChannel.ReleaseCandidate)]
    public async Task TheNarrowerChannels_FallBackToDeveloperBuilds_WithNothingElse(QmmUpdateChannel channel)
    {
        await Assert.That(_policy.Eligible(channel, OnlyDeveloper)).IsEquivalentTo(OnlyDeveloper);
    }

    [Test]
    public async Task ReleaseCandidates_TakesStableReleasesAndCandidates_ButNoDeveloperBuilds()
    {
        await Assert.That(_policy.Eligible(QmmUpdateChannel.ReleaseCandidate, AllKinds))
            .IsEquivalentTo(["v1.3.0-rc.1", "v1.2.0", "v1.2.0-rc.2"]);
    }

    [Test]
    public async Task ReleaseCandidates_TakesCandidates_WithoutStableReleases()
    {
        await Assert.That(_policy.Eligible(QmmUpdateChannel.ReleaseCandidate, NoStable)).IsEquivalentTo(["v1.3.0-rc.1"]);
    }

    [Test]
    public async Task Developer_TakesEveryKind()
    {
        await Assert.That(_policy.Eligible(QmmUpdateChannel.Developer, AllKinds)).IsEquivalentTo(AllKinds);
    }

    [Test]
    public async Task BuildMetadata_DoesNotChangeTheKind()
    {
        await Assert.That(_policy.Eligible(QmmUpdateChannel.Stable, ["1.2.4-dev.3+abc", "1.2.3+abc"])).IsEquivalentTo(["1.2.3+abc"]);
    }

    [Test]
    public async Task OtherPreReleasesAndNonVersions_AreNeverEligible()
    {
        string[] others = ["0.0.1-dryrun.5", "1.2.4-beta.1", "latest"];

        foreach (var channel in Enum.GetValues<QmmUpdateChannel>())
        {
            await Assert.That(_policy.Eligible(channel, others)).IsEmpty();
            await Assert.That(_policy.Eligible(channel, [.. others, "1.0.0-dev.1"])).IsEquivalentTo(["1.0.0-dev.1"]);
        }
    }

    [Test]
    public async Task NoTags_AreNoEligibleTags()
    {
        await Assert.That(_policy.Eligible(QmmUpdateChannel.Stable, [])).IsEmpty();
    }
}