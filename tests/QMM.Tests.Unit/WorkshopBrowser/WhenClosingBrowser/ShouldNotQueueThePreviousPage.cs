using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenClosingBrowser;

/// <summary>
/// Spec "Toolbar Add to queue": closing the window forgets the page, so the toolbar's Add can't queue the item the
/// previous window showed.
/// </summary>
public class ShouldNotQueueThePreviousPage
{
    private const string Item = "https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966";

    private readonly WorkshopBrowserViewModelBuilder _builder = new();

    private FakeWorkshopWebView WebView => _builder.WebViews.Last;

    [Test]
    public async Task WhileTheWindowIsClosed()
    {
        var browser = _builder.Build();
        browser.Open();
        WebView.Follow(new Uri(Item));

        browser.Close();

        await Assert.That(browser.AddToQueueCommand.CanExecute(null)).IsFalse();
        await Assert.That(browser.Page.ItemId).IsNull();
        await Assert.That(browser.CurrentUrl).IsNull();
        await Assert.That(browser.Address).IsEmpty();
    }

    [Test]
    public async Task AndForgetsTheNotice()
    {
        _builder.AddToQueue.Notice = "Added 1 to the queue: Double Backpack Size.";
        var browser = _builder.Build();
        browser.Open();
        WebView.Follow(new Uri(Item));
        await browser.AddToQueueCommand.ExecuteAsync(null);

        browser.Close();

        await Assert.That(browser.Notice).IsNull();
    }
}