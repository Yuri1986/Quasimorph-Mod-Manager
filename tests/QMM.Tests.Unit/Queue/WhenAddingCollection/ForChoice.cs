using NSubstitute;

using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Queue.Services;
using QMM.Core.Queue.Models;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.Queue.WhenAddingCollection;

/// <summary>
/// Spec acceptance test 14: a collection URL brings up the "Add all / Add missing only" choice, and the queue only
/// ever holds items.
/// </summary>
public class ForChoice : AddToQueueWorkflowTestBase
{
    private static readonly WorkshopCollection Collection = new(100, [11, 12, 13], []);

    public ForChoice() => WithCollections(Collection);

    private MessageDialogViewModel CollectionDialog =>
        (MessageDialogViewModel)Dialogs.Shown.Single(dialog => dialog.Title == AddToQueueWorkflow.CollectionTitle).ViewModel!;

    [Test]
    public async Task ACollectionUrl_AsksAddMissingOnly_AddAll_OrCancel()
    {
        Type("https://steamcommunity.com/sharedfiles/filedetails/?id=100");

        await Workflow.AddAsync();

        var dialog = CollectionDialog;
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Question);
        await Assert.That(dialog.Buttons.Select(button => button.Text)).IsEquivalentTo(
            [AddToQueueWorkflow.AddMissingButton, AddToQueueWorkflow.AddAllButton, AddToQueueWorkflow.CancelButton],
            CollectionOrdering.Matching);
        await Assert.That(dialog.Message).Contains("Workshop item 100 is a collection of 3 items.");
    }

    [Test]
    public async Task AddAll_QueuesEveryChildItem_InSteamsOrder_AndNotTheCollection()
    {
        WithInstalled(12);
        Dialogs.Answer(AddToQueueWorkflow.AddAllButton);

        var notice = (await Workflow.AddInputsAsync([Input(100)])).Notice;

        await Assert.That(QueuedIds).IsEquivalentTo([11UL, 12UL, 13UL], CollectionOrdering.Matching);
        await Assert.That(notice).IsEqualTo("Added 3 to the queue: Mod 11, Mod 12, Mod 13.");
    }

    [Test]
    public async Task AddMissingOnly_SkipsItemsAlreadyInTheModsFolder()
    {
        WithInstalled(12);
        Dialogs.Answer(AddToQueueWorkflow.AddMissingButton);

        await Workflow.AddInputsAsync([Input(100)]);

        await Assert.That(QueuedIds).IsEquivalentTo([11UL, 13UL], CollectionOrdering.Matching);
        await Assert.That(CollectionDialog.Message).Contains("1 of them is already installed.");
    }

    [Test]
    public async Task AddMissingOnly_WithEverythingInstalled_QueuesNothing_AndSaysSo()
    {
        WithInstalled(11, 12, 13);
        Dialogs.Answer(AddToQueueWorkflow.AddMissingButton);

        var notice = (await Workflow.AddInputsAsync([Input(100)])).Notice;

        await Assert.That(Queue.Entries).IsEmpty();
        await Assert.That(notice).IsEqualTo("Every item of collection 100 is already installed.");
        await Resolver.DidNotReceiveWithAnyArgs().ResolveAsync(default!, default);
    }

    [Test]
    public async Task CancelOrClosingTheChoice_QueuesNothingFromTheCollection_ButTheOtherItems()
    {
        Dialogs.Answer(AddToQueueWorkflow.CancelButton);

        var notice = (await Workflow.AddInputsAsync([Input(7), Input(100)])).Notice;

        await Assert.That(QueuedIds).IsEquivalentTo([7UL], CollectionOrdering.Matching);
        await Assert.That(notice).IsEqualTo("Added 1 to the queue: Mod 7. Collection 100 wasn't added.");
    }

    [Test]
    public async Task ItemsAndCollectionChildren_AreResolvedTogether_InOneCall()
    {
        Dialogs.Answer(AddToQueueWorkflow.AddAllButton);

        await Workflow.AddInputsAsync([Input(7), Input(100)]);

        await Resolver.Received(1).ResolveAsync(
            Arg.Is<IReadOnlyList<ulong>>(ids => ids.SequenceEqual(new ulong[] { 7, 11, 12, 13 })),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task TheModsFolder_IsOnlyScanned_WhenThereIsACollection()
    {
        await Workflow.AddInputsAsync([Input(7)]);

        await Library.DidNotReceiveWithAnyArgs().LoadAsync(default);
        await Assert.That(Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task AnUnreadableModsFolder_CountsNothingAsInstalled()
    {
        Library.LoadAsync(Arg.Any<CancellationToken>()).Returns<Task<QMM.Core.Library.Models.LibrarySnapshot>>(_ => throw new IOException("locked"));
        Dialogs.Answer(AddToQueueWorkflow.AddMissingButton);

        await Workflow.AddInputsAsync([Input(100)]);

        await Assert.That(QueuedIds).IsEquivalentTo([11UL, 12UL, 13UL], CollectionOrdering.Matching);
    }
}