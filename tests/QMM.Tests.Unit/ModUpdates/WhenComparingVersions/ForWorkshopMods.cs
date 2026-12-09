using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenComparingVersions;

public class ForWorkshopMods
{
    private static readonly DateTimeOffset Baseline = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly LibraryFixture _fixture = new();
    private readonly ModVersionComparer _comparer = new();

    private InstalledMod Mod(DateTimeOffset? baseline, bool pinned = false)
    {
        var source = new WorkshopModSource(3348894966, pinned);
        return _fixture.Mod("3348894966 Mod", "Mod", source, state: new ModStateEntry("3348894966 Mod", "Mod", "Mod", source, baseline, FakeClock.DefaultStart));
    }

    private static RemoteModVersion Remote(DateTimeOffset updatedAt) => new(RemoteModVersionKind.Available, updatedAt);

    [Test]
    public async Task ANewerTimeUpdated_IsOutdated()
    {
        await Assert.That(_comparer.IsOutdated(Mod(Baseline), Remote(Baseline.AddSeconds(1)))).IsTrue();
    }

    [Test]
    public async Task TheSameOrAnOlderTimeUpdated_IsNotOutdated()
    {
        await Assert.That(_comparer.IsOutdated(Mod(Baseline), Remote(Baseline))).IsFalse();
        await Assert.That(_comparer.IsOutdated(Mod(Baseline), Remote(Baseline.AddDays(-1)))).IsFalse();
    }

    [Test]
    public async Task AnUnknownBaseline_IsNeverOutdated()
    {
        await Assert.That(_comparer.IsOutdated(Mod(null), Remote(Baseline.AddYears(1)))).IsFalse();
    }

    [Test]
    public async Task APinnedMod_IsNewerButNeverOutdated()
    {
        var pinned = Mod(Baseline, pinned: true);

        await Assert.That(_comparer.IsNewer(pinned, Remote(Baseline.AddSeconds(1)))).IsTrue();
        await Assert.That(_comparer.IsOutdated(pinned, Remote(Baseline.AddSeconds(1)))).IsFalse();
        await Assert.That(_comparer.IsNewer(pinned, Remote(Baseline))).IsFalse();
    }

    [Test]
    public async Task ARemovedItem_IsNotOutdated()
    {
        await Assert.That(_comparer.IsOutdated(Mod(Baseline), RemoteModVersion.RemovedFromWorkshop)).IsFalse();
    }

    [Test]
    public async Task ManualAndArchiveMods_AreNeverOutdated()
    {
        var manual = _fixture.Mod("MCM", "Crynano_ModConfigMenu");
        var archive = _fixture.Mod("Zipped", "Zipped", new ArchiveModSource("mod.zip", "ab", FakeClock.DefaultStart));

        await Assert.That(_comparer.IsOutdated(manual, Remote(Baseline))).IsFalse();
        await Assert.That(_comparer.IsOutdated(archive, Remote(Baseline))).IsFalse();
    }
}