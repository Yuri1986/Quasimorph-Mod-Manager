using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.Workshop.Services;

namespace QMM.Tests.Unit.Queue.WhenClassifyingInput;

public class ForWorkshopInput
{
    private readonly ModInputClassifier _classifier = new(new WorkshopUrls(new QueryStringReader()), new GitHubUrls());

    [Test]
    [Arguments("3348894966")]
    [Arguments("  3348894966  ")]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966")]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966&searchtext=backpack")]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails?searchtext=&id=3348894966")]
    [Arguments("http://steamcommunity.com/workshop/filedetails/?id=3348894966")]
    [Arguments("https://www.steamcommunity.com/sharedfiles/filedetails/?id=3348894966")]
    [Arguments("steamcommunity.com/sharedfiles/filedetails/?id=3348894966")]
    [Arguments("HTTPS://SteamCommunity.com/SharedFiles/FileDetails/?ID=3348894966")]
    public async Task AnIdOrItemUrl_IsAWorkshopId(string text)
    {
        var result = _classifier.Classify(text).Single();

        await Assert.That(result.Kind).IsEqualTo(ModInputKind.Workshop);
        await Assert.That(result.WorkshopId).IsEqualTo(3348894966UL);
        await Assert.That(result.Text).IsEqualTo(text.Trim());
    }

    [Test]
    public async Task SeveralLinesAndCommas_AreEachClassified_InOrder()
    {
        var text = "3348894966, 3469678797\r\n\r\nhttps://steamcommunity.com/sharedfiles/filedetails/?id=3781456854\n,";

        var ids = string.Join(" ", _classifier.Classify(text).Select(input => input.WorkshopId));

        await Assert.That(ids).IsEqualTo("3348894966 3469678797 3781456854");
    }

    [Test]
    public async Task EmptyText_GivesNothing()
    {
        await Assert.That(_classifier.Classify("  \n , \r\n")).IsEmpty();
    }
}