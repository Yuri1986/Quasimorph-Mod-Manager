using QMM.Core.WorkshopApi.Models;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Integration.WorkshopApi.WhenReplayingSteamAnswers;

public class ForCollection : ReplayTestBase
{
    [Test]
    public async Task ExpandsToItsChildItems_AndListsNestedCollections()
    {
        var result = await Client.GetCollectionsAsync([1000000100]);

        await Assert.That(result.Value!.Single().Status).IsEqualTo(WorkshopCollectionStatus.Ok);
        await Assert.That(result.Value!.Single().ItemIds).IsEquivalentTo([3348894966UL, 1000000101UL], CollectionOrdering.Matching);
        await Assert.That(result.Value!.Single().CollectionIds).IsEquivalentTo([1000000200UL], CollectionOrdering.Matching);
    }

    [Test]
    public async Task ASingleItem_IsNotACollection()
    {
        var result = await Client.GetCollectionsAsync([3348894966]);

        await Assert.That(result.Value!.Single().Status).IsEqualTo(WorkshopCollectionStatus.NotACollection);
    }
}