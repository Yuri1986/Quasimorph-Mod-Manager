using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingDetails;

public class ForQuasimorphItem : WorkshopApiTestBase
{
    [Test]
    public async Task MapsTitleAndUpdateTime()
    {
        var client = Client(_ => Json(Details(Item(3348894966))));

        var result = await client.GetDetailsAsync([3348894966]);

        var lookup = result.Value!.Single();
        await Assert.That(lookup.Status).IsEqualTo(WorkshopItemStatus.Ok);
        await Assert.That(lookup.Details).IsEqualTo(new WorkshopItemDetails(
            3348894966,
            "Mod 3348894966",
            DateTimeOffset.FromUnixTimeSeconds(1_700_000_000)));
    }

    [Test]
    public async Task MapsTheCreator_SentAsAString()
    {
        var item = Item(3348894966);
        item["creator"] = "76561197960287930";
        var client = Client(_ => Json(Details(item)));

        var result = await client.GetDetailsAsync([3348894966]);

        await Assert.That(result.Value!.Single().Details!.CreatorId).IsEqualTo(76561197960287930UL);
    }

    [Test]
    public async Task AMissingOrZeroCreator_IsNone()
    {
        var zero = Item(2);
        zero["creator"] = "0";
        var client = Client(_ => Json(Details(Item(1), zero)));

        var result = await client.GetDetailsAsync([1, 2]);

        await Assert.That(result.Value!.Select(lookup => lookup.Details!.CreatorId)).IsEquivalentTo(new ulong?[] { null, null });
    }

    [Test]
    public async Task AcceptsNumbersSentAsNumbersOrStrings()
    {
        const string json = """
            {"response":{"result":1,"resultcount":1,"publishedfiledetails":[
              {"publishedfileid":3348894966,"result":1,"title":"T","time_updated":"1700000000",
               "file_size":42,"consumer_app_id":"2059170","preview_url":""}]}}
            """;
        var client = Client(_ => Json(json));

        var result = await client.GetDetailsAsync([3348894966]);

        var details = result.Value!.Single().Details!;
        await Assert.That(details.TimeUpdated).IsEqualTo(DateTimeOffset.FromUnixTimeSeconds(1_700_000_000));
    }
}