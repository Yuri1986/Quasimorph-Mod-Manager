using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingDetails;

public class ForItemOfAnotherApp : WorkshopApiTestBase
{
    [Test]
    public async Task IsRejectedAsWrongApp_WithoutDetails()
    {
        var client = Client(_ => Json(Details(Item(1, appId: 294100), Item(2))));

        var result = await client.GetDetailsAsync([1, 2]);

        await Assert.That(result.IsSuccess).IsTrue();
        var rejected = result.Value![0];
        await Assert.That(rejected.Status).IsEqualTo(WorkshopItemStatus.WrongApp);
        await Assert.That(rejected.Details).IsNull();
        await Assert.That(rejected.ConsumerAppId).IsEqualTo(294100u);
        await Assert.That(result.Value[1].Status).IsEqualTo(WorkshopItemStatus.Ok);
    }

    [Test]
    public async Task WithoutAnAppId_IsRejectedAsWrongApp()
    {
        var item = Item(1);
        item.Remove("consumer_app_id");
        var client = Client(_ => Json(Details(item)));

        var result = await client.GetDetailsAsync([1]);

        await Assert.That(result.Value!.Single().Status).IsEqualTo(WorkshopItemStatus.WrongApp);
    }
}