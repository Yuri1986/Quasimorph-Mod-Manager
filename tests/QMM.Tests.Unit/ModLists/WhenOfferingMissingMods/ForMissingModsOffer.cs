using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.App.ModLists.Services;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Library.Services;
using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;
using QMM.Core.Queue.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Queue.Services;

namespace QMM.Tests.Unit.ModLists.WhenOfferingMissingMods;

public class ForMissingModsOffer
{
    private readonly RecordingDialogService _dialogs = new();
    private readonly ScriptedAddToQueueWorkflow _queue = new();

    private MissingModsOffer Offer() => new(
        new ModListComposer(),
        _dialogs,
        new ShortListFormatter(),
        new ModInputClassifier(new WorkshopUrls(new QueryStringReader()), new GitHubUrls()),
        _queue,
        new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()));

    [Test]
    public async Task NothingMissing_AsksNothing()
    {
        await Offer().OfferAsync(new ModList("Empty", []), []);

        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task OnlyHandInstalledMods_AreListedWithoutAnOffer()
    {
        await Offer().OfferAsync(new ModList("Hand", [new ModListEntry("Manual", "By hand")]), []);

        var shown = _dialogs.Shown.Single();
        await Assert.That(shown.Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(shown.Title).IsEqualTo("Mods missing");
        await Assert.That(shown.Message).Contains("By hand (installed by hand, QMM can't download it)");
        await Assert.That(_queue.Inputs).IsEmpty();
    }

    [Test]
    public async Task AnAcceptedOffer_QueuesTheWorkshopAndGitHubEntries()
    {
        _dialogs.Answer(true);

        await Offer().OfferAsync(
            new ModList("Shared", [new ModListEntry("A", "A", WorkshopId: 7), new ModListEntry("B", "B", GitHubRepository: "o/r")]),
            []);

        await Assert.That(_queue.Inputs.Single().Select(input => input.Text))
            .IsEquivalentTo(["7", "https://github.com/o/r"]);
    }
}