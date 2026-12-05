using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingDetails;

public class ForBannedItem : WorkshopApiTestBase
{
    [Test]
    public async Task BannedOne_IsBanned_WithItsDetailsAndSteamsReason()
    {
        var item = Item(1);
        item["banned"] = 1;
        item["ban_reason"] = "  Malware  ";
        var client = Client(_ => Json(Details(item, Item(2))));

        var result = await client.GetDetailsAsync([1, 2]);

        var banned = result.Value![0];
        await Assert.That(banned.Status).IsEqualTo(WorkshopItemStatus.Banned);
        await Assert.That(banned.BanReason).IsEqualTo("Malware");
        await Assert.That(banned.Details!.Title).IsEqualTo("Mod 1");
        await Assert.That(banned.BannedDescription).IsEqualTo("is banned on the Workshop (Steam: Malware)");
        await Assert.That(result.Value[1].Status).IsEqualTo(WorkshopItemStatus.Ok);
    }

    [Test]
    public async Task WithoutAReason_TheDescriptionOnlySaysBanned()
    {
        var item = Item(1);
        item["banned"] = 1;
        item["ban_reason"] = string.Empty;
        var client = Client(_ => Json(Details(item)));

        var banned = (await client.GetDetailsAsync([1])).Value!.Single();

        await Assert.That(banned.BanReason).IsNull();
        await Assert.That(banned.BannedDescription).IsEqualTo(WorkshopItemLookup.BannedReason);
    }

    [Test]
    [Arguments("true")]
    [Arguments("\"1\"")]
    public async Task OtherSpellingsOfTheFlag_AreBanned(string flag)
    {
        var client = Client(_ => Json(Details(Item(1)).Replace("\"result\":1,\"title\"", $"\"result\":1,\"banned\":{flag},\"title\"", StringComparison.Ordinal)));

        var result = await client.GetDetailsAsync([1]);

        await Assert.That(result.Value!.Single().Status).IsEqualTo(WorkshopItemStatus.Banned);
    }

    [Test]
    [Arguments("0")]
    [Arguments("false")]
    [Arguments("null")]
    [Arguments("\"\"")]
    public async Task ZeroOrAnOddValue_IsNotBanned(string flag)
    {
        var client = Client(_ => Json(Details(Item(1)).Replace("\"result\":1,\"title\"", $"\"result\":1,\"banned\":{flag},\"title\"", StringComparison.Ordinal)));

        var result = await client.GetDetailsAsync([1]);

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(result.Value!.Single().Status).IsEqualTo(WorkshopItemStatus.Ok);
    }

    [Test]
    public async Task ABannedItemOfAnotherApp_IsWrongApp()
    {
        var item = Item(1, appId: 294100);
        item["banned"] = 1;
        var client = Client(_ => Json(Details(item)));

        var result = await client.GetDetailsAsync([1]);

        await Assert.That(result.Value!.Single().Status).IsEqualTo(WorkshopItemStatus.WrongApp);
    }
}