using QMM.Core.Library.Models;
using QMM.Core.ModLists.Models;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library.WhenAskingModSource;

public class ForListEntries
{
    [Test]
    public async Task AWorkshopSource_NamesItsWorkshopId()
    {
        await Assert.That(new WorkshopModSource(3348894966).ToListEntry("DoubleBackpack", "Double Backpack"))
            .IsEqualTo(new ModListEntry("DoubleBackpack", "Double Backpack", WorkshopId: 3348894966));
    }

    [Test]
    public async Task AGitHubSource_NamesItsRepository()
    {
        var source = new GitHubModSource("owner", "repo", "*.zip", "v1", null, false);

        await Assert.That(source.ToListEntry("Tweaks", "Tweaks"))
            .IsEqualTo(new ModListEntry("Tweaks", "Tweaks", GitHubRepository: "owner/repo"));
    }

    [Test]
    public async Task ArchiveAndManualSources_NameNoDownload()
    {
        await Assert.That(new ArchiveModSource("mod.zip", null, FakeClock.DefaultStart).ToListEntry("Zipped", "Zipped"))
            .IsEqualTo(new ModListEntry("Zipped", "Zipped"));
        await Assert.That(new ManualModSource().ToListEntry("MCM", null)).IsEqualTo(new ModListEntry("MCM"));
    }
}