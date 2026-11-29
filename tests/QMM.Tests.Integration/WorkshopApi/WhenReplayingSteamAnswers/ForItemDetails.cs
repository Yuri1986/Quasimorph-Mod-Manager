using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Integration.WorkshopApi.WhenReplayingSteamAnswers;

public class ForItemDetails : ReplayTestBase
{
    [Test]
    public async Task AcceptsTheQuasimorphMod_RejectsTheOtherApp_AndReportsTheMissingItem()
    {
        var result = await Client.GetDetailsAsync([3348894966, 1000000001, 1000000002]);

        await Assert.That(result.IsSuccess).IsTrue();
        var lookups = result.Value!;
        await Assert.That(lookups[0].Status).IsEqualTo(WorkshopItemStatus.Ok);
        await Assert.That(lookups[0].Details).IsEqualTo(new WorkshopItemDetails(
            3348894966,
            "Double Backpack Size",
            DateTimeOffset.FromUnixTimeSeconds(1730000000),
            48213,
            WorkshopApiOptions.QuasimorphAppId,
            new Uri("https://steamuserimages-a.akamaihd.net/ugc/placeholder/3348894966/")));
        await Assert.That(lookups[1].Status).IsEqualTo(WorkshopItemStatus.WrongApp);
        await Assert.That(lookups[1].ConsumerAppId).IsEqualTo(294100u);
        await Assert.That(lookups[2].Status).IsEqualTo(WorkshopItemStatus.Unavailable);
        await Assert.That(lookups[2].SteamResult).IsEqualTo(9);
    }

    [Test]
    public async Task PostsToSteamWithQmmsUserAgent()
    {
        await Client.GetDetailsAsync([3348894966, 1000000001, 1000000002]);

        var request = Handler.Requests.Single();
        await Assert.That(request.RequestUri).IsEqualTo(
            new Uri("https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/"));
        await Assert.That(request.Headers.UserAgent.ToString()).StartsWith("QMM/");
    }
}