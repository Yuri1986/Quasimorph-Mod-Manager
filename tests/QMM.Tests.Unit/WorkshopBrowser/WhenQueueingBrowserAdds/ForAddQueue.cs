using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Operations.Models;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Services;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Models;
using QMM.Core.Queue.Models;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Tests.Common.Operations.Services;
using QMM.Tests.Common.Queue.Services;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenQueueingBrowserAdds;

/// <summary>
/// <see cref="WorkshopAddQueue" />: the browser's Adds run one at a time in the order they came, through the guard,
/// the queue and the Required items check.
/// </summary>
public class ForAddQueue
{
    private const string Item = "https://steamcommunity.com/sharedfiles/filedetails/?id=3842888790";

    private readonly ScriptedOperationGuard _guard = new();
    private readonly ScriptedAddToQueueWorkflow _workflow = new();
    private readonly IRequiredItemsCheck _requiredItems = Substitute.For<IRequiredItemsCheck>();
    private readonly FakeDownloadQueue _queue = new();
    private readonly Dictionary<ulong, IReadOnlyList<WorkshopRequiredItem>> _required = [];
    private readonly List<string?> _notices = [];
    private static readonly string?[] QueueNotice = ["Added 1 to the queue."];
    private static readonly string?[] BothNotices = ["Added 1 to the queue. Also queued 1 required item."];

    public ForAddQueue()
    {
        _requiredItems
            .CheckAsync(
                Arg.Any<IReadOnlyList<QueueEntry>>(),
                Arg.Any<IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>>?>(),
                Arg.Any<CancellationToken>())
            .Returns((string?)null);
    }

    [Test]
    public async Task AnAdd_QueuesThePage_AfterTheGuard_AndShowsTheNotice()
    {
        _workflow.Notice = "Added 1 to the queue.";

        await Build().AddAsync(3842888790, new Uri(Item), _required, _notices.Add);

        await Assert.That(_guard.Requests).IsEquivalentTo([Operation.AddFromWorkshop]);
        await Assert.That(_workflow.Inputs.Single().Single())
            .IsEqualTo(new ClassifiedInput(Item, ModInputKind.Workshop, WorkshopId: 3842888790));
        await Assert.That(_notices).IsEquivalentTo(QueueNotice);
    }

    [Test]
    public async Task AnAddWithoutAPage_QueuesTheId()
    {
        await Build().AddAsync(3842888790, null, _required, _notices.Add);

        await Assert.That(_workflow.Inputs.Single().Single().Text).IsEqualTo("3842888790");
    }

    [Test]
    public async Task ACancelledGuard_QueuesNothing_AndShowsNoNotice()
    {
        _guard.Decision = GuardDecision.Refused;

        await Build().AddAsync(3842888790, null, _required, _notices.Add);

        await Assert.That(_workflow.Inputs).IsEmpty();
        await Assert.That(_notices).IsEmpty();
    }

    [Test]
    public async Task TheRequiredItemsNotice_FollowsTheQueueNotice()
    {
        var entry = new QueueEntry(new WorkshopModSource(3842888790), "Flensed", null, DateTimeOffset.UnixEpoch);
        _workflow.Notice = "Added 1 to the queue.";
        _workflow.AddedEntries.Add(entry);
        _requiredItems
            .CheckAsync(
                Arg.Is<IReadOnlyList<QueueEntry>>(entries => entries.SequenceEqual(new[] { entry })),
                _required,
                Arg.Any<CancellationToken>())
            .Returns("Also queued 1 required item.");

        await Build().AddAsync(3842888790, null, _required, _notices.Add);

        await Assert.That(_notices).IsEquivalentTo(BothNotices);
    }

    [Test]
    public async Task AnItemAlreadyQueued_IsStillCheckedWhenItsPageListedRequiredItems()
    {
        var entry = new QueueEntry(new WorkshopModSource(3842888790), "Flensed", null, DateTimeOffset.UnixEpoch);
        _queue.With(entry);
        _required[3842888790] = [new WorkshopRequiredItem(3732022272, "Augments")];

        await Build().AddAsync(3842888790, null, _required, _notices.Add);

        await _requiredItems.Received(1).CheckAsync(
            Arg.Is<IReadOnlyList<QueueEntry>>(entries => entries.SequenceEqual(new[] { entry })),
            _required,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ASecondAdd_WaitsForTheFirst_AndIsBusyUntilBothAreDone()
    {
        var answer = new TaskCompletionSource<GuardDecision>();
        _guard.PendingAnswer = answer;
        var adds = Build();
        var busy = new List<bool>();
        adds.IsBusyChanged += (_, _) => busy.Add(adds.IsBusy);

        var first = adds.AddAsync(3842888790, null, _required, _notices.Add);
        var second = adds.AddAsync(3732022272, null, _required, _notices.Add);
        await Assert.That(adds.IsBusy).IsTrue();
        await Assert.That(_guard.Requests).Count().IsEqualTo(1);

        _guard.PendingAnswer = null;
        answer.SetResult(GuardDecision.Proceed);
        await Task.WhenAll(first, second);

        await Assert.That(_workflow.Inputs.Select(inputs => inputs.Single().WorkshopId))
            .IsEquivalentTo([(ulong?)3842888790, 3732022272], CollectionOrdering.Matching);
        await Assert.That(adds.IsBusy).IsFalse();
        await Assert.That(busy).IsEquivalentTo([true, true, true, false], CollectionOrdering.Matching);
    }

    [Test]
    public async Task AFailedAdd_FaultsItsTask_AndTheNextAddStillRuns()
    {
        var answer = new TaskCompletionSource<GuardDecision>();
        _guard.PendingAnswer = answer;
        var adds = Build();
        var first = adds.AddAsync(3842888790, null, _required, _notices.Add);
        _guard.PendingAnswer = null;
        var second = adds.AddAsync(3732022272, null, _required, _notices.Add);

        var failure = new InvalidOperationException("guard broke");
        answer.SetException(failure);

        await Assert.That(async () => await first).Throws<InvalidOperationException>();
        await second;
        await Assert.That(_workflow.Inputs.Select(inputs => inputs.Single().WorkshopId))
            .IsEquivalentTo([(ulong?)3732022272], CollectionOrdering.Matching);
        await Assert.That(adds.IsBusy).IsFalse();
    }

    private WorkshopAddQueue Build() =>
        new(_guard, _workflow, _requiredItems, _queue, NullLogger<WorkshopAddQueue>.Instance);
}