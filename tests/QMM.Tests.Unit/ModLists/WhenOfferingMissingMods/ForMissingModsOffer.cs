using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.App.Dialogs.ViewModels;
using QMM.App.ModLists.Models;
using QMM.App.ModLists.Services;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Library.Services;
using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Library.Services;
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
        new GitHubUrls(),
        _queue,
        new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()));

    [Test]
    public async Task NothingMissing_AsksNothing()
    {
        await Offer().OfferAsync(new ModList("Empty", []), []);

        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task NothingMissing_AnswersSo()
    {
        var answer = await Offer().OfferAsync(new ModList("Empty", []), []);

        await Assert.That(answer.Choice).IsEqualTo(MissingModsChoice.NothingMissing);
        await Assert.That(answer.Missing).IsEmpty();
    }

    [Test]
    public async Task OnlyHandInstalledMods_AreListedWithoutAnOffer_ButCanBeRemoved()
    {
        var answer = await Offer().OfferAsync(new ModList("Hand", [new ModListEntry("Manual", "By hand")]), []);

        var shown = _dialogs.Shown.Single();
        await Assert.That(shown.Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(shown.Title).IsEqualTo("Mods missing");
        await Assert.That(shown.Message).Contains("By hand (installed by hand, QMM can't download it)");
        await Assert.That(shown.Buttons).IsEquivalentTo(["Remove from list", "OK"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(answer.Choice).IsEqualTo(MissingModsChoice.Keep);
        await Assert.That(_queue.Inputs).IsEmpty();
    }

    [Test]
    public async Task OnlyHandInstalledMods_MakeOkTheDefault_NotRemoveFromList()
    {
        await Offer().OfferAsync(new ModList("Hand", [new ModListEntry("Manual", "By hand")]), []);

        var dialog = (MessageDialogViewModel)_dialogs.Shown.Single().ViewModel!;
        await Assert.That(dialog.Buttons.Select(button => (button.Text, button.IsDefault)))
            .IsEquivalentTo([("Remove from list", false), ("OK", true)], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task TheOffer_KeepsQueueForDownloadAsTheDefault()
    {
        await Offer().OfferAsync(new ModList("Shared", [new ModListEntry("A", "A", WorkshopId: 7)]), []);

        var dialog = (MessageDialogViewModel)_dialogs.Shown.Single().ViewModel!;
        await Assert.That(dialog.Buttons.Single(button => button.IsDefault).Text).IsEqualTo("Queue for download");
    }

    [Test]
    public async Task TheOffer_KeepsItsChoices_AndAddsRemoveFromList()
    {
        await Offer().OfferAsync(new ModList("Shared", [new ModListEntry("A", "A", WorkshopId: 7)]), []);

        var shown = _dialogs.Shown.Single();
        await Assert.That(shown.Kind).IsEqualTo(DialogKind.Question);
        await Assert.That(shown.Buttons)
            .IsEquivalentTo(["Queue for download", "Remove from list", "Not now"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task AnAcceptedOffer_QueuesTheWorkshopAndGitHubEntries()
    {
        _dialogs.Answer(MissingModsChoice.QueueForDownload);

        var answer = await Offer().OfferAsync(
            new ModList("Shared", [new ModListEntry("A", "A", WorkshopId: 7), new ModListEntry("B", "B", GitHubRepository: "o/r")]),
            []);

        await Assert.That(_queue.Inputs.Single().Select(input => input.Text))
            .IsEquivalentTo(["7", "https://github.com/o/r"]);
        await Assert.That(answer.Choice).IsEqualTo(MissingModsChoice.QueueForDownload);
    }

    [Test]
    public async Task AnAcceptedOffer_QueuesTheEntriesTypedValues()
    {
        _dialogs.Answer(MissingModsChoice.QueueForDownload);

        await Offer().OfferAsync(
            new ModList("Shared", [new ModListEntry("A", "A", WorkshopId: 7), new ModListEntry("B", "B", GitHubRepository: "o/r")]),
            []);

        var inputs = _queue.Inputs.Single();
        await Assert.That(inputs[0]).IsEqualTo(new ClassifiedInput("7", ModInputKind.Workshop, WorkshopId: 7));
        await Assert.That(inputs[1]).IsEqualTo(
            new ClassifiedInput("https://github.com/o/r", ModInputKind.GitHub, GitHub: new GitHubRepositoryReference("o", "r", null)));
    }

    [Test]
    public async Task AnAcceptedOffer_LeavesOutAWorkshopIdOfZero()
    {
        _dialogs.Answer(MissingModsChoice.QueueForDownload);

        await Offer().OfferAsync(
            new ModList("Shared", [new ModListEntry("Zero", "Zero", WorkshopId: 0), new ModListEntry("A", "A", WorkshopId: 7)]),
            []);

        await Assert.That(_queue.Inputs.Single().Select(input => input.Text)).IsEquivalentTo(["7"]);
    }

    [Test]
    public async Task RemoveFromList_QueuesNothing_AndNamesTheEntriesShown()
    {
        _dialogs.Answer("Remove from list");
        var installed = new ModListEntry("Installed");
        var gone = new ModListEntry("Gone", "Gone", WorkshopId: 7);
        var manual = new ModListEntry("Manual", "By hand");

        var answer = await Offer().OfferAsync(
            new ModList("Shared", [installed, gone, manual]),
            [new LibraryFixture().Mod("Installed", "Installed")]);

        await Assert.That(answer.Choice).IsEqualTo(MissingModsChoice.RemoveFromList);
        await Assert.That(answer.Missing).IsEquivalentTo([gone, manual], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(_queue.AddCalls).IsEqualTo(0);
    }

    [Test]
    public async Task ClosingTheOffer_KeepsTheEntries_AndQueuesNothing()
    {
        var answer = await Offer().OfferAsync(new ModList("Shared", [new ModListEntry("A", "A", WorkshopId: 7)]), []);

        await Assert.That(answer.Choice).IsEqualTo(MissingModsChoice.Keep);
        await Assert.That(_queue.AddCalls).IsEqualTo(0);
    }
}