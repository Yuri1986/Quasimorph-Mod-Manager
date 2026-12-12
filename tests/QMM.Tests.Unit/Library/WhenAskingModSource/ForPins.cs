using QMM.Core.Library.Models;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library.WhenAskingModSource;

public class ForPins
{
    private static readonly GitHubModSource GitHub = new("owner", "repo", "*.zip", "v1", FakeClock.DefaultStart, true);

    [Test]
    public async Task AWorkshopSource_IsPinnedAndUnpinned_KeepingItsId()
    {
        var pinned = new WorkshopModSource(3348894966).AsPinned();

        await Assert.That(pinned).IsEqualTo(new WorkshopModSource(3348894966, Pinned: true));
        await Assert.That(pinned!.IsPinned).IsTrue();
        await Assert.That(pinned.AsUnpinned()).IsEqualTo(new WorkshopModSource(3348894966));
        await Assert.That(new WorkshopModSource(3348894966).IsPinned).IsFalse();
    }

    [Test]
    public async Task AGitHubSource_IsPinnedAndUnpinned_KeepingEverythingElse()
    {
        var pinned = GitHub.AsPinned();

        await Assert.That(pinned).IsEqualTo(GitHub with { Pinned = true });
        await Assert.That(pinned!.IsPinned).IsTrue();
        await Assert.That(pinned.AsUnpinned()).IsEqualTo(GitHub);
        await Assert.That(GitHub.IsPinned).IsFalse();
    }

    [Test]
    public async Task ArchiveAndManualSources_CantBePinned()
    {
        ModSource[] sources = [new ArchiveModSource("mod.zip", null, FakeClock.DefaultStart), new ManualModSource()];

        foreach (var source in sources)
        {
            await Assert.That(source.IsPinned).IsFalse();
            await Assert.That(source.AsPinned()).IsNull();
            await Assert.That(source.AsUnpinned()).IsNull();
        }
    }
}