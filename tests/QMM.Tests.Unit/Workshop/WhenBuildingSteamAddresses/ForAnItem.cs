using QMM.Core.Http.Services;
using QMM.Core.Workshop.Services;

namespace QMM.Tests.Unit.Workshop.WhenBuildingSteamAddresses;

public class ForAnItem
{
    private readonly WorkshopUrls _urls = new(new QueryStringReader());

    [Test]
    public async Task TheDetailPage_IsTheSharedFilesPage()
    {
        await Assert.That(_urls.DetailPage(3348894966).AbsoluteUri)
            .IsEqualTo("https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966");
    }

    [Test]
    public async Task TheChangeNotes_AreTheChangelogPage()
    {
        await Assert.That(_urls.ChangeNotesPage(3348894966).AbsoluteUri)
            .IsEqualTo("https://steamcommunity.com/sharedfiles/filedetails/changelog/3348894966");
    }

    [Test]
    public async Task ABuiltDetailPage_ReadsBackItsId()
    {
        await Assert.That(_urls.TryGetItemId(_urls.DetailPage(42), out var id)).IsTrue();
        await Assert.That(id).IsEqualTo(42UL);
    }
}