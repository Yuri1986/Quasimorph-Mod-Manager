using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Queue.WhenResolvingBadges;

public class ForInstalledMods
{
    private static readonly DateTimeOffset Old = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset New = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly LibraryFixture _fixture = new();
    private readonly QueueStatusResolver _resolver = new(new ModVersionComparer(), new QueueActivity());

    private static QueueEntry Entry(ulong id, DateTimeOffset? timeUpdated = null, string? error = null) =>
        new(new WorkshopModSource(id), "T", timeUpdated, FakeClock.DefaultStart, error);

    private InstalledMod Installed(ulong id, DateTimeOffset? baseline, bool pinned = false)
    {
        var source = new WorkshopModSource(id, pinned);
        var folder = $"{id} Mod";
        return _fixture.Mod(folder, "Mod", source, state: new ModStateEntry(folder, "Mod", "Mod", source, baseline, FakeClock.DefaultStart));
    }

    [Test]
    public async Task AnItemNotInTheModsFolder_IsQueued()
    {
        await Assert.That(_resolver.Resolve(Entry(1), [Installed(2, null)])).IsEqualTo(QueueEntryStatus.Queued);
    }

    [Test]
    public async Task AnInstalledItem_IsInstalled_WhenItsBaselineIsNotOlder()
    {
        await Assert.That(_resolver.Resolve(Entry(1, New), [Installed(1, New)])).IsEqualTo(QueueEntryStatus.Installed);
        await Assert.That(_resolver.Resolve(Entry(1, null), [Installed(1, Old)])).IsEqualTo(QueueEntryStatus.Installed);
        await Assert.That(_resolver.Resolve(Entry(1, New), [Installed(1, null)])).IsEqualTo(QueueEntryStatus.Installed);
    }

    [Test]
    public async Task AnInstalledItemWithAnOlderBaseline_HasAnUpdate()
    {
        await Assert.That(_resolver.Resolve(Entry(1, New), [Installed(1, Old)])).IsEqualTo(QueueEntryStatus.UpdateAvailable);
    }

    [Test]
    public async Task APinnedInstalledItem_IsPinned_EvenWithAnOlderBaseline()
    {
        await Assert.That(_resolver.Resolve(Entry(1, New), [Installed(1, Old, pinned: true)])).IsEqualTo(QueueEntryStatus.Pinned);
        await Assert.That(_resolver.Resolve(Entry(1, null), [Installed(1, null, pinned: true)])).IsEqualTo(QueueEntryStatus.Pinned);
    }

    [Test]
    public async Task AFolderNamedByTheId_CountsAsInstalled()
    {
        var byName = _fixture.Mod("3348894966 Double Backpack Size", "DoubleBackpackSize", new WorkshopModSource(3348894966));

        await Assert.That(_resolver.Resolve(Entry(3348894966), [byName])).IsEqualTo(QueueEntryStatus.Installed);
    }

    [Test]
    public async Task AnEntryWithAnError_IsFailed()
    {
        await Assert.That(_resolver.Resolve(Entry(1, error: "x"), [Installed(1, null)])).IsEqualTo(QueueEntryStatus.Failed);
    }
}