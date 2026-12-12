using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library.WhenAskingModSource;

public class ForNewerVersions
{
    private static readonly DateTimeOffset Baseline = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static ModStateEntry State(ModSource source, DateTimeOffset? timeUpdated) =>
        new("Mod", "Mod", "Mod", source, timeUpdated, FakeClock.DefaultStart);

    private static RemoteModVersion Version(DateTimeOffset updatedAt, string? tag = null) =>
        new(RemoteModVersionKind.Available, updatedAt, tag);

    [Test]
    public async Task AWorkshopSource_IsUpdatedByALaterTimeUpdated_OnlyWithAKnownBaseline()
    {
        var source = new WorkshopModSource(3348894966);

        await Assert.That(source.IsUpdatedBy(Version(Baseline.AddSeconds(1)), State(source, Baseline))).IsTrue();
        await Assert.That(source.IsUpdatedBy(Version(Baseline), State(source, Baseline))).IsFalse();
        await Assert.That(source.IsUpdatedBy(Version(Baseline.AddYears(1)), State(source, null))).IsFalse();
        await Assert.That(source.IsUpdatedBy(Version(Baseline.AddYears(1)), null)).IsFalse();
    }

    [Test]
    public async Task AGitHubSource_IsUpdatedByALaterReleaseWithAnotherTag()
    {
        var source = new GitHubModSource("owner", "repo", "*.zip", "v1.0", Baseline, false);

        await Assert.That(source.IsUpdatedBy(Version(Baseline.AddDays(1), "v1.1"), null)).IsTrue();
        await Assert.That(source.IsUpdatedBy(Version(Baseline.AddDays(1), "v1.0"), null)).IsFalse();
        await Assert.That(source.IsUpdatedBy(Version(Baseline.AddDays(-1), "v0.9"), null)).IsFalse();
        await Assert.That(source.IsUpdatedBy(Version(Baseline.AddDays(1)), null)).IsFalse();
    }

    [Test]
    public async Task AGitHubSource_WithAnUnknownReleaseDate_IsUpdatedByAnyOtherTag()
    {
        var source = new GitHubModSource("owner", "repo", "*.zip", "v1.0", null, false);

        await Assert.That(source.IsUpdatedByRelease("v1.1", Baseline)).IsTrue();
        await Assert.That(source.IsUpdatedByRelease("v1.0", Baseline)).IsFalse();
    }

    [Test]
    public async Task ArchiveAndManualSources_AreNeverUpdated()
    {
        ModSource[] sources = [new ArchiveModSource("mod.zip", null, FakeClock.DefaultStart), new ManualModSource()];

        foreach (var source in sources)
        {
            await Assert.That(source.IsUpdatedBy(Version(Baseline.AddYears(1), "v9"), State(source, Baseline))).IsFalse();
        }
    }
}