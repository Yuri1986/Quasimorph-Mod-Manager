using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Queue.WhenResolvingCandidates;

public class ForSteamAnswers
{
    private static readonly DateTimeOffset Updated = new(2025, 6, 7, 8, 9, 10, TimeSpan.Zero);

    private readonly IWorkshopApiClient _api = Substitute.For<IWorkshopApiClient>();
    private readonly WorkshopQueueCandidateResolver _resolver;

    public ForSteamAnswers()
    {
        _resolver = new WorkshopQueueCandidateResolver(_api, new FakeClock(), NullLogger<WorkshopQueueCandidateResolver>.Instance);
    }

    private static WorkshopItemLookup Ok(ulong id, string title) =>
        new(id, WorkshopItemStatus.Ok, 1, new WorkshopItemDetails(id, title, Updated, 100, 2059170, null), 2059170);

    [Test]
    public async Task UsableItems_BecomeEntriesWithTitleAndTimeUpdated()
    {
        _api.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>([Ok(3348894966, "Double Backpack Size")]));

        var result = await _resolver.ResolveAsync([3348894966, 3348894966]);

        await Assert.That(result.Entries).IsEquivalentTo(
            [new QueueEntry(new WorkshopModSource(3348894966), "Double Backpack Size", Updated, FakeClock.DefaultStart)]);
        await Assert.That(result.Rejected).IsEmpty();
        await Assert.That(result.Warning).IsNull();
        await _api.Received(1).GetDetailsAsync(
            Arg.Is<IEnumerable<ulong>>(ids => ids.SequenceEqual(new ulong[] { 3348894966 })),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task UnavailableAndWrongAppItems_AreRejected_WithTheirReasons()
    {
        _api.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>(
            [
                new WorkshopItemLookup(1, WorkshopItemStatus.Unavailable, 9, null, null),
                new WorkshopItemLookup(2, WorkshopItemStatus.WrongApp, 1, null, 294100),
                Ok(3, "Fine"),
            ]));

        var result = await _resolver.ResolveAsync([1, 2, 3]);

        await Assert.That(result.Entries.Select(entry => entry.WorkshopId)).IsEquivalentTo(new ulong?[] { 3 });
        await Assert.That(result.Rejected).IsEquivalentTo(
        [
            new RejectedInput("1", WorkshopQueueCandidateResolver.UnavailableReason),
            new RejectedInput("2", WorkshopQueueCandidateResolver.WrongAppReason),
        ]);
    }

    [Test]
    public async Task ABannedItem_IsRejected_WithSteamsReason()
    {
        var details = new WorkshopItemDetails(4, "Bad", Updated, 100, 2059170, null);
        _api.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>(
                [new WorkshopItemLookup(4, WorkshopItemStatus.Banned, 1, details, 2059170, "Malware")]));

        var result = await _resolver.ResolveAsync([4]);

        await Assert.That(result.Entries).IsEmpty();
        await Assert.That(result.Rejected).IsEquivalentTo(
            [new RejectedInput("4", "is banned on the Workshop (Steam: Malware)")]);
    }

    [Test]
    public async Task WhenSteamCantBeAsked_EveryItemIsQueuedWithoutATitle_WithAWarning()
    {
        _api.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>(
                new WorkshopApiError(WorkshopApiErrorKind.Network, "offline")));

        var result = await _resolver.ResolveAsync([1, 2]);

        await Assert.That(result.Entries.Select(entry => entry.DisplayTitle))
            .IsEquivalentTo(["Workshop item 1", "Workshop item 2"]);
        await Assert.That(result.Entries.All(entry => entry.TimeUpdated is null)).IsTrue();
        await Assert.That(result.Warning).Contains("offline");
    }

    [Test]
    public async Task NoIds_AskNothing()
    {
        var result = await _resolver.ResolveAsync([]);

        await Assert.That(result.Entries).IsEmpty();
        await _api.DidNotReceiveWithAnyArgs().GetDetailsAsync(default!, default);
    }
}