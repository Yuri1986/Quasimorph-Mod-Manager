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

public class ForWorkflow : AddToQueueWorkflowTestBase
{
    [Test]
    public async Task TheGuard_ChecksAddFromWorkshop_AndARefusalShowsNoDialog()
    {
        Guard.Decision = GuardDecision.Refused;

        var notice = await Workflow.AddAsync();

        await Assert.That(notice).IsNull();
        await Assert.That(Guard.Requests).IsEquivalentTo([Operation.AddFromWorkshop]);
        await Assert.That(Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task TypedIds_AreQueued_WithTheirTitles()
    {
        Type("3348894966\nhttps://steamcommunity.com/sharedfiles/filedetails/?id=3469678797");

        var notice = await Workflow.AddAsync();

        await Assert.That(Queue.Entries.Select(entry => entry.Title)).IsEquivalentTo(["Mod 3348894966", "Mod 3469678797"]);
        await Assert.That(notice).IsEqualTo("Added 2 to the queue: Mod 3348894966, Mod 3469678797.");
        await Assert.That(Dialogs.Shown.Count).IsEqualTo(1);
    }

    [Test]
    public async Task AnAlreadyQueuedId_IsAShortNotice_NotADialog()
    {
        Queue.With(Entry(3348894966, "Double Backpack Size"));
        Type("3348894966");

        var notice = await Workflow.AddAsync();

        await Assert.That(notice).IsEqualTo("Already queued: Mod 3348894966.");
        await Assert.That(Queue.Entries.Count).IsEqualTo(1);
        await Assert.That(Dialogs.Shown.Count).IsEqualTo(1);
    }

    [Test]
    public async Task RejectedLines_AndItemsSteamRejects_AreListedInOneDialog()
    {
        Resolver.ResolveAsync(Arg.Any<IReadOnlyList<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopQueueCandidates([], [new RejectedInput("1", WorkshopQueueCandidateResolver.UnavailableReason)], null));
        Type("nope\n1");

        var notice = await Workflow.AddAsync();

        var message = Dialogs.Shown[Dialogs.Shown.Count - 1];
        await Assert.That(message.Title).IsEqualTo(AddToQueueWorkflow.NotAddedTitle);
        await Assert.That(message.Message).Contains($"nope: {ModInputClassifier.UnknownReason}");
        await Assert.That(message.Message).Contains($"1: {WorkshopQueueCandidateResolver.UnavailableReason}");
        await Assert.That(notice).IsEqualTo("2 items weren't added.");
    }

    [Test]
    public async Task ACancelledDialog_QueuesNothing()
    {
        var notice = await Workflow.AddAsync();

        await Assert.That(notice).IsNull();
        await Assert.That(Queue.Entries).IsEmpty();
        await Resolver.DidNotReceiveWithAnyArgs().ResolveAsync(default!, default);
    }

    [Test]
    public async Task SteamsWarning_IsPartOfTheNotice()
    {
        Resolver.ResolveAsync(Arg.Any<IReadOnlyList<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopQueueCandidates([Entry(1, string.Empty)], [], "Steam is offline."));

        var notice = await Workflow.AddInputsAsync([new ClassifiedInput("1", ModInputKind.Workshop, WorkshopId: 1)]);

        await Assert.That(notice).IsEqualTo("Added 1 to the queue: Workshop item 1. Steam is offline.");
    }
}