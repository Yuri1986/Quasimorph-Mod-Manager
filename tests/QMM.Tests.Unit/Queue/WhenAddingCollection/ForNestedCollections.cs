using QMM.App.Dialogs.ViewModels;
using QMM.App.Queue.Services;
using QMM.Core.Queue.Models;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.Queue.WhenAddingCollection;

public class ForNestedCollections : AddToQueueWorkflowTestBase
{
    private static readonly WorkshopCollection Collection = new(100, [11], [200, 300]);

    public ForNestedCollections() => WithCollections(Collection);

    [Test]
    public async Task TheChoice_SaysTheNestedCollectionsArentAdded()
    {
        Dialogs.Answer(AddToQueueWorkflow.CancelButton);

        await Workflow.AddInputsAsync([Input(100)]);

        var dialog = (MessageDialogViewModel)Dialogs.Shown.Single().ViewModel!;
        await Assert.That(dialog.Message).Contains("It also holds 2 collections, which aren't added.");
    }

    [Test]
    public async Task AddedCollection_ListsItsNestedCollections_AsNotAdded()
    {
        Dialogs.Answer(AddToQueueWorkflow.AddAllButton);

        var notice = (await Workflow.AddInputsAsync([Input(100)])).Notice;

        await Assert.That(QueuedIds).IsEquivalentTo([11UL], CollectionOrdering.Matching);
        var notAdded = Dialogs.Shown[^1];
        await Assert.That(notAdded.Title).IsEqualTo(AddToQueueWorkflow.NotAddedTitle);
        await Assert.That(notAdded.Message).Contains("200: is a collection inside collection 100");
        await Assert.That(notAdded.Message).Contains("300: is a collection inside collection 100");
        await Assert.That(notice).IsEqualTo("Added 1 to the queue: Mod 11. 2 items weren't added.");
    }

    [Test]
    public async Task CancelledCollection_DoesntListItsNestedCollections()
    {
        Dialogs.Answer(AddToQueueWorkflow.CancelButton);

        await Workflow.AddInputsAsync([Input(100)]);

        await Assert.That(Dialogs.Shown.Count).IsEqualTo(1);
    }
}