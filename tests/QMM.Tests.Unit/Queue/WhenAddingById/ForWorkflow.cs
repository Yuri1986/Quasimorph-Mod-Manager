using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Operations.Models;
using QMM.App.Queue.Services;
using QMM.App.Queue.ViewModels;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Models;
using QMM.Core.Operations.Services;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.Settings.Models;
using QMM.Core.WorkshopApi.Models;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Operations.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Queue.WhenAddingById;

public class ForWorkflow : AddToQueueWorkflowTestBase
{
    [Test]
    public async Task WorkshopLines_AreGuardedByAddFromWorkshop_AndARefusalQueuesNothing()
    {
        Guard.Decision = GuardDecision.Refused;
        Type("3348894966\nhttps://github.com/NBKRedSpy/QM_SortToTabs");

        var notice = (await Workflow.AddAsync())?.Notice;

        await Assert.That(notice).IsNull();
        await Assert.That(Guard.Requests).IsEquivalentTo([Operation.AddFromWorkshop]);
        await Assert.That(Queue.Entries).IsEmpty();
        await Resolver.DidNotReceiveWithAnyArgs().ResolveAsync(default!, default);
    }

    [Test]
    public async Task AddAndDownloadAll_AsksToDownloadNext()
    {
        TypeAndDownload("3348894966");

        var result = await Workflow.AddAsync();

        await Assert.That(result!.DownloadNow).IsTrue();
        await Assert.That(Queue.Entries.Count).IsEqualTo(1);
    }

    [Test]
    public async Task AddToQueue_DoesNotAskToDownload()
    {
        Type("3348894966");

        var result = await Workflow.AddAsync();

        await Assert.That(result!.DownloadNow).IsFalse();
    }

    [Test]
    public async Task OnlyGitHubLines_AreGuardedByAddFromGitHub_WhichDoesNotNeedSteamCmd()
    {
        GitHubResolver.ResolveAsync(Arg.Any<IReadOnlyList<ClassifiedInput>>(), Arg.Any<CancellationToken>())
            .Returns(new GitHubQueueCandidates([], []));
        Type("https://github.com/NBKRedSpy/QM_SortToTabs");

        await Workflow.AddAsync();

        await Assert.That(Guard.Requests).IsEquivalentTo([Operation.AddFromGitHub]);
        await Assert.That(new OperationRequirementsCatalogue().Get(Operation.AddFromGitHub).Settings)
            .DoesNotContain(SettingKey.SteamCmdFolder);
        await GitHubResolver.ReceivedWithAnyArgs(1).ResolveAsync(default!, default);
    }

    [Test]
    public async Task ACancelledDialog_RunsNoGuard()
    {
        await Workflow.AddAsync();

        await Assert.That(Guard.Requests).IsEmpty();
    }

    [Test]
    public async Task TypedIds_AreQueued_WithTheirTitles()
    {
        Type("3348894966\nhttps://steamcommunity.com/sharedfiles/filedetails/?id=3469678797");

        var notice = (await Workflow.AddAsync())?.Notice;

        await Assert.That(Queue.Entries.Select(entry => entry.Title)).IsEquivalentTo(["Mod 3348894966", "Mod 3469678797"]);
        await Assert.That(notice).IsEqualTo("Added 2 to the queue: Mod 3348894966, Mod 3469678797.");
        await Assert.That(Dialogs.Shown.Count).IsEqualTo(1);
    }

    [Test]
    public async Task AnAlreadyQueuedId_IsAShortNotice_NotADialog()
    {
        Queue.With(Entry(3348894966, "Double Backpack Size"));
        Type("3348894966");

        var notice = (await Workflow.AddAsync())?.Notice;

        await Assert.That(notice).IsEqualTo("Already queued: Mod 3348894966.");
        await Assert.That(Queue.Entries.Count).IsEqualTo(1);
        await Assert.That(Dialogs.Shown.Count).IsEqualTo(1);
    }

    [Test]
    public async Task RejectedLines_AndItemsSteamRejects_AreListedInOneDialog()
    {
        Resolver.ResolveAsync(Arg.Any<IReadOnlyList<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopQueueCandidates([], [new RejectedInput("1", WorkshopItemLookup.UnavailableReason)], null));
        Type("nope\n1");

        var notice = (await Workflow.AddAsync())?.Notice;

        var message = Dialogs.Shown[Dialogs.Shown.Count - 1];
        await Assert.That(message.Title).IsEqualTo(AddToQueueWorkflow.NotAddedTitle);
        await Assert.That(message.Message).Contains($"nope: {ModInputClassifier.UnknownReason}");
        await Assert.That(message.Message).Contains($"1: {WorkshopItemLookup.UnavailableReason}");
        await Assert.That(notice).IsEqualTo("2 items weren't added.");
    }

    [Test]
    public async Task ACancelledDialog_QueuesNothing()
    {
        var notice = (await Workflow.AddAsync())?.Notice;

        await Assert.That(notice).IsNull();
        await Assert.That(Queue.Entries).IsEmpty();
        await Resolver.DidNotReceiveWithAnyArgs().ResolveAsync(default!, default);
    }

    [Test]
    public async Task SteamsWarning_IsPartOfTheNotice()
    {
        Resolver.ResolveAsync(Arg.Any<IReadOnlyList<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopQueueCandidates([Entry(1, string.Empty)], [], "Steam is offline."));

        var notice = (await Workflow.AddInputsAsync([new ClassifiedInput("1", ModInputKind.Workshop, WorkshopId: 1)])).Notice;

        await Assert.That(notice).IsEqualTo("Added 1 to the queue: Workshop item 1. Steam is offline.");
    }

    [Test]
    public async Task AGitHubUrl_IsResolvedAndQueued_NextToWorkshopIds()
    {
        var gitHub = new QueueEntry(
            new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "QM_SortToTabs-*.zip", "v1.5.2", FakeClock.DefaultStart, false),
            "QM_SortToTabs",
            FakeClock.DefaultStart,
            FakeClock.DefaultStart,
            AssetName: "QM_SortToTabs-1.5.2.zip");
        GitHubResolver.ResolveAsync(Arg.Any<IReadOnlyList<ClassifiedInput>>(), Arg.Any<CancellationToken>())
            .Returns(new GitHubQueueCandidates([gitHub], []));
        Type("3348894966\nhttps://github.com/NBKRedSpy/QM_SortToTabs");

        var notice = (await Workflow.AddAsync())?.Notice;

        await Assert.That(Queue.Entries.Select(entry => entry.Title)).IsEquivalentTo(["Mod 3348894966", "QM_SortToTabs"]);
        await Assert.That(notice).IsEqualTo("Added 1 to the queue: Mod 3348894966. Added 1 to the queue: QM_SortToTabs.");
        await GitHubResolver.Received(1).ResolveAsync(
            Arg.Is<IReadOnlyList<ClassifiedInput>>(inputs => inputs.Count == 1 && inputs[0].GitHub!.Repository == "QM_SortToTabs"),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AGitHubRepositoryWithoutAUsableRelease_IsListedWithItsReason()
    {
        GitHubResolver.ResolveAsync(Arg.Any<IReadOnlyList<ClassifiedInput>>(), Arg.Any<CancellationToken>())
            .Returns(new GitHubQueueCandidates([], [new RejectedInput("https://github.com/o/r", "o/r has no published release.")]));

        var notice = (await Workflow.AddInputsAsync(
            [new ClassifiedInput("https://github.com/o/r", ModInputKind.GitHub, GitHub: new GitHubRepositoryReference("o", "r", null))])).Notice;

        await Assert.That(Dialogs.Shown.Single().Message).IsEqualTo("https://github.com/o/r: o/r has no published release.");
        await Assert.That(notice).IsEqualTo("1 item wasn't added.");
        await Resolver.DidNotReceiveWithAnyArgs().ResolveAsync(default!, default);
    }
}