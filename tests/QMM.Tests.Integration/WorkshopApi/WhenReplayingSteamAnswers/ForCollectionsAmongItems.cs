using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Queue.Services;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Integration.WorkshopApi.WhenReplayingSteamAnswers;

public class ForCollectionsAmongItems : ReplayTestBase
{
    [Test]
    public async Task OneBatchedCall_SplitsTheCollectionFromTheItem()
    {
        var expander = new WorkshopCollectionExpander(Client, NullLogger<WorkshopCollectionExpander>.Instance);

        var expansion = await expander.ExpandAsync([3348894966, 1000000100]);

        await Assert.That(Handler.Requests.Count).IsEqualTo(1);
        await Assert.That(expansion.ItemIds).IsEquivalentTo([3348894966UL]);
        var collection = expansion.Collections.Single();
        await Assert.That(collection.Id).IsEqualTo(1000000100UL);
        await Assert.That(collection.ItemIds).IsEquivalentTo([3348894966UL, 1000000101UL], CollectionOrdering.Matching);
        await Assert.That(collection.NestedCollectionIds).IsEquivalentTo([1000000200UL]);
        await Assert.That(expansion.Warning).IsNull();
    }
}