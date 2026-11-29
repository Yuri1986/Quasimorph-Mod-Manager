using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.Queue.Services;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.Queue.WhenExpandingCollections;

public class ForSteamAnswers
{
    private readonly IWorkshopApiClient _api = Substitute.For<IWorkshopApiClient>();
    private readonly WorkshopCollectionExpander _expander;

    public ForSteamAnswers() => _expander = new WorkshopCollectionExpander(_api, NullLogger<WorkshopCollectionExpander>.Instance);

    private void Answer(params WorkshopCollectionLookup[] lookups) =>
        _api.GetCollectionsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopApiResult<IReadOnlyList<WorkshopCollectionLookup>>(lookups));

    [Test]
    public async Task Collections_AreSplitFromItems_WithTheirChildren_AndOrderIsKept()
    {
        Answer(
            new(1, WorkshopCollectionStatus.NotACollection, 1, [], []),
            new(100, WorkshopCollectionStatus.Ok, 1, [11, 12], [200]),
            new(2, WorkshopCollectionStatus.NotACollection, 1, [], []));

        var expansion = await _expander.ExpandAsync([1, 100, 2]);

        await Assert.That(expansion.ItemIds).IsEquivalentTo([1UL, 2UL], CollectionOrdering.Matching);
        var collection = expansion.Collections.Single();
        await Assert.That(collection.Id).IsEqualTo(100UL);
        await Assert.That(collection.ItemIds).IsEquivalentTo([11UL, 12UL], CollectionOrdering.Matching);
        await Assert.That(collection.NestedCollectionIds).IsEquivalentTo([200UL]);
        await Assert.That(expansion.Warning).IsNull();
    }

    [Test]
    public async Task AnIdSteamDoesntKnow_StaysAnItem_SoTheDetailsCheckGivesTheReason()
    {
        Answer(new WorkshopCollectionLookup(5, WorkshopCollectionStatus.Unavailable, 9, [], []));

        var expansion = await _expander.ExpandAsync([5]);

        await Assert.That(expansion.ItemIds).IsEquivalentTo([5UL]);
        await Assert.That(expansion.Collections).IsEmpty();
    }

    [Test]
    public async Task DuplicateIds_AreAskedOnce()
    {
        Answer(new WorkshopCollectionLookup(1, WorkshopCollectionStatus.NotACollection, 1, [], []));

        await _expander.ExpandAsync([1, 1]);

        await _api.Received(1).GetCollectionsAsync(
            Arg.Is<IEnumerable<ulong>>(ids => ids.SequenceEqual(new ulong[] { 1 })),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task NoIds_AskSteamNothing()
    {
        var expansion = await _expander.ExpandAsync([]);

        await Assert.That(expansion.ItemIds).IsEmpty();
        await _api.DidNotReceiveWithAnyArgs().GetCollectionsAsync(default!, default);
    }

    [Test]
    public async Task WhenSteamCantBeAsked_EveryIdIsAnItem_WithAWarning()
    {
        _api.GetCollectionsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopApiResult<IReadOnlyList<WorkshopCollectionLookup>>(
                new WorkshopApiError(WorkshopApiErrorKind.Network, "No connection.")));

        var expansion = await _expander.ExpandAsync([1, 100]);

        await Assert.That(expansion.ItemIds).IsEquivalentTo([1UL, 100UL], CollectionOrdering.Matching);
        await Assert.That(expansion.Collections).IsEmpty();
        await Assert.That(expansion.Warning).Contains("No connection.");
    }
}