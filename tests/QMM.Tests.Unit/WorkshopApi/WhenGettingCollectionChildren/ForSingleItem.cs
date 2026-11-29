using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingCollectionChildren;

public class ForSingleItem : WorkshopApiTestBase
{
    [Test]
    [Arguments("""{"publishedfileid":"5","result":1}""")]
    [Arguments("""{"publishedfileid":"5","result":1,"children":[]}""")]
    public async Task IsNotACollection(string entry)
    {
        var client = Client(_ => Json($$$"""{"response":{"result":1,"resultcount":1,"collectiondetails":[{{{entry}}}]}}"""));

        var result = await client.GetCollectionChildrenAsync(5);

        await Assert.That(result.Value!.Status).IsEqualTo(WorkshopCollectionStatus.NotACollection);
        await Assert.That(result.Value.ItemIds).IsEmpty();
    }
}