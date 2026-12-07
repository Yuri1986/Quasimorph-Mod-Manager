using QMM.Core.Http.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenClassifyingPages;

/// <summary>
/// Spec "Workshop browser", page mode: detail, browse, hub or other, from the URL; the ID from <c>id=</c>.
/// </summary>
public class ForWorkshopUrls
{
    private readonly WorkshopPageClassifier _classifier = new(new WorkshopUrls(new QueryStringReader()), new QueryStringReader(), new QMM.Core.WorkshopApi.Models.WorkshopApiOptions());

    [Test]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966", WorkshopPageMode.Detail, 3348894966UL)]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails?id=3348894966&searchtext=bag", WorkshopPageMode.Detail, 3348894966UL)]
    [Arguments("https://steamcommunity.com/workshop/filedetails/?searchtext=&id=3469678797", WorkshopPageMode.Detail, 3469678797UL)]
    [Arguments("https://www.steamcommunity.com/SharedFiles/FileDetails/?ID=3348894966", WorkshopPageMode.Detail, 3348894966UL)]
    [Arguments("https://steamcommunity.com/workshop/browse/?appid=2059170", WorkshopPageMode.Browse, null)]
    [Arguments("https://steamcommunity.com/workshop/browse/?appid=2059170&browsesort=trend&p=2", WorkshopPageMode.Browse, null)]
    [Arguments("https://steamcommunity.com/workshop/browse/?appid=294100", WorkshopPageMode.Other, null)]
    [Arguments("https://steamcommunity.com/app/2059170/workshop/", WorkshopPageMode.Hub, null)]
    [Arguments("https://steamcommunity.com/app/2059170/workshop", WorkshopPageMode.Hub, null)]
    [Arguments("https://steamcommunity.com/app/2059170/discussions/", WorkshopPageMode.Other, null)]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=12345", WorkshopPageMode.Detail, null)]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966x", WorkshopPageMode.Detail, null)]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/", WorkshopPageMode.Detail, null)]
    [Arguments("https://example.com/sharedfiles/filedetails/?id=3348894966", WorkshopPageMode.Other, null)]
    [Arguments("about:blank", WorkshopPageMode.Other, null)]
    public async Task TheModeAndIdComeFromTheUrl(string url, WorkshopPageMode mode, ulong? id)
    {
        var page = _classifier.Classify(new Uri(url));

        await Assert.That(page.Mode).IsEqualTo(mode);
        await Assert.That(page.ItemId).IsEqualTo(id);
    }

    [Test]
    public async Task ACollectionPage_HasItsId_ForTheToolbar()
    {
        // Collections use the same item URL; the queue's add workflow expands them (F13b).
        var page = _classifier.Classify(new Uri("https://steamcommunity.com/sharedfiles/filedetails/?id=2992374851"));

        await Assert.That(page.ItemId).IsEqualTo(2992374851UL);
    }
}