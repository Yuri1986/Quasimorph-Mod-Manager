using QMM.App.WorkshopBrowser.Services;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenOfferingRequiredItems;

/// <summary>
/// Spec "Required items": when a mod is added, offer to queue its required items that aren't installed.
/// </summary>
public class ForAddedMod
{
    private static readonly WorkshopRequiredItem Augments = new(3732022272, "Visible Augments");
    private static readonly WorkshopRequiredItem Squad = new(3776322157, "Squad: More operatives");
    private static readonly WorkshopRequiredItem Control = new(3782563603, string.Empty);

    private readonly FakeInstalledWorkshopItems _installed = new();
    private readonly FakeDownloadQueue _queue = new();
    private readonly RecordingDialogService _dialogs = new();
    private readonly ScriptedAddToQueueWorkflow _add = new() { Notice = "Added 2 to the queue." };

    [Test]
    public async Task OnlyMissingItems_AreOffered_AndQueuedOnYes()
    {
        _installed.With(Augments.Id);
        _queue.With(new QueueEntry(new WorkshopModSource(Squad.Id), "Squad", null, DateTimeOffset.UnixEpoch));
        _dialogs.Answer(true);

        var notice = await CreateOffer().OfferAsync(["Visibly Flensed Augments"], [Augments, Squad, Control]);

        var question = _dialogs.Shown.Single();
        await Assert.That(question.Title).IsEqualTo(RequiredItemsOffer.Title);
        await Assert.That(question.Message!).Contains("Visibly Flensed Augments");
        await Assert.That(question.Message!).Contains("Workshop item 3782563603");
        await Assert.That(question.Message!).DoesNotContain("Visible Augments (");
        await Assert.That(_add.Inputs.Single()).IsEquivalentTo(
            [new ClassifiedInput("3782563603", ModInputKind.Workshop, WorkshopId: 3782563603)]);
        await Assert.That(notice).IsEqualTo("Added 2 to the queue.");
    }

    [Test]
    public async Task ANo_QueuesNothing()
    {
        _dialogs.Answer(false);

        var notice = await CreateOffer().OfferAsync(["Mod"], [Augments]);

        await Assert.That(_dialogs.Shown.Count).IsEqualTo(1);
        await Assert.That(_add.Inputs).IsEmpty();
        await Assert.That(notice).IsNull();
    }

    [Test]
    public async Task NothingMissing_AsksNothing()
    {
        _installed.With(Augments.Id, Squad.Id);

        var notice = await CreateOffer().OfferAsync(["Mod"], [Augments, Squad]);

        await Assert.That(_dialogs.Shown).IsEmpty();
        await Assert.That(notice).IsNull();
    }

    private RequiredItemsOffer CreateOffer() => new(_installed, _queue, _dialogs, _add);
}