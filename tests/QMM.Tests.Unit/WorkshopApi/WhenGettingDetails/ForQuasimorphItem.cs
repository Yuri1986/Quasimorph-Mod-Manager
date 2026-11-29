using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingDetails;

public class ForQuasimorphItem : WorkshopApiTestBase
{
    [Test]
    public async Task MapsTitleUpdateTimeSizeAppAndPreview()
    {
        var client = Client(_ => Json(Details(Item(3348894966))));

        var result = await client.GetDetailsAsync([3348894966]);

        var lookup = result.Value!.Single();
        await Assert.That(lookup.Status).IsEqualTo(WorkshopItemStatus.Ok);
        await Assert.That(lookup.SteamResult).IsEqualTo(1);
        await Assert.That(lookup.Details).IsEqualTo(new WorkshopItemDetails(
            3348894966,
            "Mod 3348894966",
            DateTimeOffset.FromUnixTimeSeconds(1_700_000_000),
            12345,
            AppId,
            new Uri("https://images.test/3348894966.png")));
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
        await Assert.That(details.FileSize).IsEqualTo(42);
        await Assert.That(details.TimeUpdated).IsEqualTo(DateTimeOffset.FromUnixTimeSeconds(1_700_000_000));
        await Assert.That(details.PreviewUrl).IsNull();
    }
}