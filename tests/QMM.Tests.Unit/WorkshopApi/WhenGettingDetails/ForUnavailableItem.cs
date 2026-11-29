using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingDetails;

public class ForUnavailableItem : WorkshopApiTestBase
{
    [Test]
    public async Task ANonOkResult_IsUnavailable_WithSteamsCode()
    {
        const string json = """
            {"response":{"result":1,"resultcount":1,"publishedfiledetails":[{"publishedfileid":"5","result":9}]}}
            """;
        var client = Client(_ => Json(json));

        var result = await client.GetDetailsAsync([5]);

        var lookup = result.Value!.Single();
        await Assert.That(lookup.Status).IsEqualTo(WorkshopItemStatus.Unavailable);
        await Assert.That(lookup.SteamResult).IsEqualTo(9);
        await Assert.That(lookup.Details).IsNull();
    }

    [Test]
    public async Task AnIdMissingFromTheAnswer_IsUnavailable_WithCodeZero()
    {
        var client = Client(_ => Json(Details(Item(1))));

        var result = await client.GetDetailsAsync([1, 2]);

        await Assert.That(result.Value![1].Status).IsEqualTo(WorkshopItemStatus.Unavailable);
        await Assert.That(result.Value[1].SteamResult).IsEqualTo(0);
    }
}