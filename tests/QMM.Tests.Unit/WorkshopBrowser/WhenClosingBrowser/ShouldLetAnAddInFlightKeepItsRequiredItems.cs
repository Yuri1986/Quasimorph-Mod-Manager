using QMM.App.Operations.Models;
using QMM.App.WorkshopBrowser.Services;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenClosingBrowser;

/// <summary>
/// Closing the window forgets the pages' required items for the next window, but an Add that came in before the close
/// keeps the lists it came with, so it still offers the page's required items.
/// </summary>
public class ShouldLetAnAddInFlightKeepItsRequiredItems
{
    private const string Item = "https://steamcommunity.com/sharedfiles/filedetails/?id=3842888790";

    private readonly WorkshopBrowserViewModelBuilder _builder = new();

    private FakeWorkshopWebView WebView => _builder.WebViews.Last;

    [Test]
    public async Task WhenTheWindowClosesWhileTheGuardIsAsking()
    {
        _builder.Queue.With(new QueueEntry(new WorkshopModSource(3842888790), "Flensed", null, DateTimeOffset.UnixEpoch));
        _builder.Dialogs.Answer(false);
        var answer = new TaskCompletionSource<GuardDecision>();
        _builder.Guard.PendingAnswer = answer;
        var browser = _builder.Build();
        browser.Open();
        WebView.Follow(new Uri(Item));
        WebView.Post("""{"type":"required","id":"3842888790","required":[{"id":"3776322157","title":"Squad"}]}""");
        var adding = browser.AddToQueueCommand.ExecuteAsync(null);

        browser.Close();
        answer.SetResult(GuardDecision.Proceed);
        await adding;

        var offer = _builder.Dialogs.Shown.Single();
        await Assert.That(offer.Title).IsEqualTo(RequiredItemsOffer.Title);
        await Assert.That(offer.Message).Contains("Squad (3776322157)");
    }
}