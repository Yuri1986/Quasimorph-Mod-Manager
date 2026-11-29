using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingCollectionChildren;

public class ForUnavailableId : WorkshopApiTestBase
{
    [Test]
    [Arguments("""[{"publishedfileid":"5","result":9}]""", 9)]
    [Arguments("[]", 0)]
    public async Task IsUnavailable_WithSteamsCode(string entries, int steamResult)
    {
        var client = Client(_ => Json($$$"""{"response":{"result":1,"collectiondetails":{{{entries}}}}}"""));

        var result = await client.GetCollectionChildrenAsync(5);

        await Assert.That(result.Value!.Status).IsEqualTo(WorkshopCollectionStatus.Unavailable);
        await Assert.That(result.Value.SteamResult).IsEqualTo(steamResult);
    }

    [Test]
    public async Task ANetworkFailure_IsReportedAsAnError()
    {
        var client = Client(HttpResponseMessage (_) => throw new HttpRequestException("down"));

        var result = await client.GetCollectionChildrenAsync(5);

        await Assert.That(result.Error!.Kind).IsEqualTo(WorkshopApiErrorKind.Network);
    }
}