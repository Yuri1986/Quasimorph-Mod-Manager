using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Operations.Models;
using QMM.App.Queue.Services;
using QMM.App.Queue.ViewModels;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Models;
using QMM.Core.Operations.Services;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Operations.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Queue.WhenAddingById;

public class ForWorkflow
{
    private readonly ScriptedOperationGuard _guard = new();
    private readonly RecordingDialogService _dialogs = new();
    private readonly IWorkshopQueueCandidateResolver _resolver = Substitute.For<IWorkshopQueueCandidateResolver>();
    private readonly FakeDownloadQueue _queue = new();
    private readonly AddToQueueWorkflow _workflow;

    public ForWorkflow()
    {
        _workflow = new AddToQueueWorkflow(
            _guard,
            _dialogs,
            new ModInputClassifier(),
            _resolver,
            _queue,
            new OperationTracker(),
            NullLogger<AddToQueueWorkflow>.Instance);
        _resolver.ResolveAsync(Arg.Any<IReadOnlyList<ulong>>(), Arg.Any<CancellationToken>()).Returns(call =>
            new WorkshopQueueCandidates([.. call.Arg<IReadOnlyList<ulong>>().Select(id => Entry(id, $"Mod {id}"))], [], null));
    }

    private static QueueEntry Entry(ulong id, string title) =>
        new(new WorkshopModSource(id), title, null, FakeClock.DefaultStart);

    private void Type(string text) => _dialogs.AnswerDialog<AddByIdViewModel>(dialog =>
    {
        dialog.Text = text;
        dialog.AddCommand.Execute(null);
        return dialog.Result;
    });

    [Test]
    public async Task TheGuard_ChecksAddFromWorkshop_AndARefusalShowsNoDialog()
    {
        _guard.Decision = GuardDecision.Refused;

        var notice = await _workflow.AddAsync();

        await Assert.That(notice).IsNull();
        await Assert.That(_guard.Requests).IsEquivalentTo([Operation.AddFromWorkshop]);
        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task TypedIds_AreQueued_WithTheirTitles()
    {
        Type("3348894966\nhttps://steamcommunity.com/sharedfiles/filedetails/?id=3469678797");

        var notice = await _workflow.AddAsync();

        await Assert.That(_queue.Entries.Select(entry => entry.Title)).IsEquivalentTo(["Mod 3348894966", "Mod 3469678797"]);
        await Assert.That(notice).IsEqualTo("Added 2 to the queue: Mod 3348894966, Mod 3469678797.");
        await Assert.That(_dialogs.Shown.Count).IsEqualTo(1);
    }

    [Test]
    public async Task AnAlreadyQueuedId_IsAShortNotice_NotADialog()
    {
        _queue.With(Entry(3348894966, "Double Backpack Size"));
        Type("3348894966");

        var notice = await _workflow.AddAsync();

        await Assert.That(notice).IsEqualTo("Already queued: Mod 3348894966.");
        await Assert.That(_queue.Entries.Count).IsEqualTo(1);
        await Assert.That(_dialogs.Shown.Count).IsEqualTo(1);
    }

    [Test]
    public async Task RejectedLines_AndItemsSteamRejects_AreListedInOneDialog()
    {
        _resolver.ResolveAsync(Arg.Any<IReadOnlyList<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopQueueCandidates([], [new RejectedInput("1", WorkshopQueueCandidateResolver.UnavailableReason)], null));
        Type("nope\n1");

        var notice = await _workflow.AddAsync();

        var message = _dialogs.Shown[_dialogs.Shown.Count - 1];
        await Assert.That(message.Title).IsEqualTo(AddToQueueWorkflow.NotAddedTitle);
        await Assert.That(message.Message).Contains($"nope: {ModInputClassifier.UnknownReason}");
        await Assert.That(message.Message).Contains($"1: {WorkshopQueueCandidateResolver.UnavailableReason}");
        await Assert.That(notice).IsEqualTo("2 items weren't added.");
    }

    [Test]
    public async Task ACancelledDialog_QueuesNothing()
    {
        var notice = await _workflow.AddAsync();

        await Assert.That(notice).IsNull();
        await Assert.That(_queue.Entries).IsEmpty();
        await _resolver.DidNotReceiveWithAnyArgs().ResolveAsync(default!, default);
    }

    [Test]
    public async Task SteamsWarning_IsPartOfTheNotice()
    {
        _resolver.ResolveAsync(Arg.Any<IReadOnlyList<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopQueueCandidates([Entry(1, string.Empty)], [], "Steam is offline."));

        var notice = await _workflow.AddInputsAsync([new ClassifiedInput("1", ModInputKind.Workshop, WorkshopId: 1)]);

        await Assert.That(notice).IsEqualTo("Added 1 to the queue: Workshop item 1. Steam is offline.");
    }
}