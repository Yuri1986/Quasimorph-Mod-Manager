using QMM.App.Operations.Models;
using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenClosingBrowser;

/// <summary>
/// An Add still running when the window closes finishes its work, but its notice doesn't greet the next window.
/// </summary>
public class ShouldNotShowTheNoticeOfAnAddInFlight
{
    private const string Item = "https://steamcommunity.com/sharedfiles/filedetails/?id=3842888790";

    private readonly WorkshopBrowserViewModelBuilder _builder = new();

    private FakeWorkshopWebView WebView => _builder.WebViews.Last;

    [Test]
    public async Task WhenTheWindowClosesWhileTheGuardIsAsking()
    {
        _builder.AddToQueue.Notice = "Added 1 to the queue: Flensed.";
        var answer = new TaskCompletionSource<GuardDecision>();
        _builder.Guard.PendingAnswer = answer;
        var browser = _builder.Build();
        browser.Open();
        WebView.Follow(new Uri(Item));
        var adding = browser.AddToQueueCommand.ExecuteAsync(null);

        browser.Close();
        answer.SetResult(GuardDecision.Proceed);
        await adding;
        browser.Open();

        await Assert.That(browser.Notice).IsNull();
        await Assert.That(_builder.AddToQueue.AddCalls).IsEqualTo(1);
    }

    [Test]
    public async Task UnlessTheWindowStaysOpen()
    {
        _builder.AddToQueue.Notice = "Added 1 to the queue: Flensed.";
        var answer = new TaskCompletionSource<GuardDecision>();
        _builder.Guard.PendingAnswer = answer;
        var browser = _builder.Build();
        browser.Open();
        WebView.Follow(new Uri(Item));
        var adding = browser.AddToQueueCommand.ExecuteAsync(null);

        answer.SetResult(GuardDecision.Proceed);
        await adding;

        await Assert.That(browser.Notice).IsEqualTo("Added 1 to the queue: Flensed.");
    }
}