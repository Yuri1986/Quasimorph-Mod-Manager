using QMM.Core.Http.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Models;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenClassifyingPages;

public class ForAnotherAppId
{
    private readonly WorkshopPageClassifier _classifier =
        new(new WorkshopUrls(new QueryStringReader()), new QueryStringReader(), new WorkshopApiOptions { AppId = 294100 });

    [Test]
    [Arguments("https://steamcommunity.com/workshop/browse/?appid=294100", WorkshopPageMode.Browse)]
    [Arguments("https://steamcommunity.com/app/294100/workshop/", WorkshopPageMode.Hub)]
    [Arguments("https://steamcommunity.com/workshop/browse/?appid=2059170", WorkshopPageMode.Other)]
    [Arguments("https://steamcommunity.com/app/2059170/workshop/", WorkshopPageMode.Other)]
    public async Task TheOptionsAppId_PicksTheBrowseAndHubPages(string url, WorkshopPageMode expected)
    {
        await Assert.That(_classifier.Classify(new Uri(url)).Mode).IsEqualTo(expected);
    }
}