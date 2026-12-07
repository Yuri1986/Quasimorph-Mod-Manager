using QMM.App.Library.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library.WhenFormattingModText;

public class ForSourcesAndStatuses
{
    private readonly ModLabelFormatter _formatter = new(new ModSourceDetector());
    private readonly ModStateFormatter _states = new(new LocalTimeFormatter(TimeProvider.System));

    [Test]
    public async Task EachSourceShowsItsIdOrRepository()
    {
        await Assert.That(_formatter.FormatSource(new WorkshopModSource(3348894966))).IsEqualTo("Workshop 3348894966");
        await Assert.That(_formatter.FormatSource(new GitHubModSource("owner", "repo", "*.zip", "v1", null, false)))
            .IsEqualTo("GitHub owner/repo");
        await Assert.That(_formatter.FormatSource(new ArchiveModSource("mod.zip", "ab", FakeClock.DefaultStart)))
            .IsEqualTo("Archive mod.zip");
        await Assert.That(_formatter.FormatSource(new ManualModSource())).IsEqualTo("Manual");
    }

    [Test]
    public async Task EveryStatusHasAText()
    {
        var texts = Enum.GetValues<ModStatus>().Select(_states.FormatStatus).ToList();

        await Assert.That(texts).Contains("Up to date");
        await Assert.That(texts).Contains("Unknown baseline");
        await Assert.That(texts).Contains("Not updatable");
        await Assert.That(texts).Contains("Disabled");
        await Assert.That(texts.Distinct().Count()).IsEqualTo(texts.Count);
    }

    [Test]
    public async Task ABanSaysWhy_WhenSteamDoes()
    {
        await Assert.That(_states.FormatBan("Malware")).IsEqualTo(
            "Steam banned this Workshop item (Malware). A ban can mean malware: consider removing the mod.");
        await Assert.That(_states.FormatBan(" ")).IsEqualTo(
            "Steam banned this Workshop item. A ban can mean malware: consider removing the mod.");
    }
}