using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenClosingBrowser;

/// <summary>
/// The required items a page reported belong to the window that saw the page: closing it forgets them, so the list
/// doesn't grow for the whole session.
/// </summary>
public class ShouldForgetThePagesRequiredItems
{
    private const string Item = "https://steamcommunity.com/sharedfiles/filedetails/?id=3842888790";

    private readonly WorkshopBrowserViewModelBuilder _builder = new();

    private FakeWorkshopWebView WebView => _builder.WebViews.Last;

    [Test]
    public async Task AfterTheWindowWasClosedAndOpenedAgain()
    {
        _builder.Queue.With(new QueueEntry(new WorkshopModSource(3842888790), "Flensed", null, DateTimeOffset.UnixEpoch));
        _builder.Dialogs.Answer(false);
        var browser = _builder.Build();
        browser.Open();
        WebView.Follow(new Uri(Item));
        WebView.Post("""{"type":"required","id":"3842888790","required":[{"id":"3776322157","title":"Squad"}]}""");

        browser.Close();
        browser.Open();
        WebView.Follow(new Uri(Item));
        await browser.AddToQueueCommand.ExecuteAsync(null);

        await Assert.That(_builder.Dialogs.Shown).IsEmpty();
    }
}