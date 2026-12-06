using QMM.Core.WorkshopApi.Models;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingCollections;

public class ForCollection : WorkshopApiTestBase
{
    private const string Answer = """
        {"response":{"result":1,"resultcount":1,"collectiondetails":[{"publishedfileid":"100","result":1,"children":[
          {"publishedfileid":"11","sortorder":1,"filetype":0},
          {"publishedfileid":"12","sortorder":2,"filetype":0},
          {"publishedfileid":"200","sortorder":3,"filetype":2}]}]}}
        """;

    [Test]
    public async Task PostsTheCollectionIdToGetCollectionDetails()
    {
        var client = Client(_ => Json(Answer));

        await client.GetCollectionsAsync([100]);

        await Assert.That(Handler.Requests.Single().RequestUri)
            .IsEqualTo(new Uri("https://steam.test/ISteamRemoteStorage/GetCollectionDetails/v1/"));
        await Assert.That(Forms.Single()["collectioncount"]).IsEqualTo("1");
        await Assert.That(Forms.Single()["publishedfileids[0]"]).IsEqualTo("100");
    }

    [Test]
    public async Task ReturnsChildItemsInOrder_AndNestedCollectionsSeparately()
    {
        var client = Client(_ => Json(Answer));

        var result = await client.GetCollectionsAsync([100]);

        await Assert.That(result.Value!.Single().Status).IsEqualTo(WorkshopCollectionStatus.Ok);
        await Assert.That(result.Value!.Single().ItemIds).IsEquivalentTo([11UL, 12UL], CollectionOrdering.Matching);
        await Assert.That(result.Value!.Single().CollectionIds).IsEquivalentTo([200UL], CollectionOrdering.Matching);
    }
}