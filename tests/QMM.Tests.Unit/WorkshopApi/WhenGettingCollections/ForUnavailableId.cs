using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingCollections;

public class ForUnavailableId : WorkshopApiTestBase
{
    [Test]
    [Arguments("""[{"publishedfileid":"5","result":9}]""")]
    [Arguments("[]")]
    public async Task IsUnavailable(string entries)
    {
        var client = Client(_ => Json($$$"""{"response":{"result":1,"collectiondetails":{{{entries}}}}}"""));

        var result = await client.GetCollectionsAsync([5]);

        await Assert.That(result.Value!.Single().Status).IsEqualTo(WorkshopCollectionStatus.Unavailable);
    }

    [Test]
    public async Task ANetworkFailure_IsReportedAsAnError()
    {
        var client = Client(HttpResponseMessage (_) => throw new HttpRequestException("down"));

        var result = await client.GetCollectionsAsync([5]);

        await Assert.That(result.Error!.Kind).IsEqualTo(WorkshopApiErrorKind.Network);
    }
}