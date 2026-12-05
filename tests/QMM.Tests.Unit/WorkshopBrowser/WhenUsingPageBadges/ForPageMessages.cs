using QMM.App.Operations.Models;
using QMM.App.WorkshopBrowser.ViewModels;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Models;
using QMM.Core.Queue.Models;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Tests.Common.WorkshopBrowser.Services;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenUsingPageBadges;

/// <summary>
/// Spec "In-page badges" and "Required items": the page script's messages reach the queue, and an added mod's required
/// items are offered.
/// </summary>
public class ForPageMessages
{
    private const string Item = "https://steamcommunity.com/sharedfiles/filedetails/?id=3842888790";
    private const string Hub = "https://steamcommunity.com/app/2059170/workshop/";

    private readonly WorkshopBrowserViewModelBuilder _builder = new();

    private FakeWorkshopWebView WebView => _builder.WebViews.Last;

    [Test]
    public async Task AnAddBadge_QueuesTheItem_AfterTheGuard()
    {
        _builder.AddToQueue.Notice = "Added 1 to the queue.";
        var browser = _builder.Build();
        browser.Open();

        WebView.Post($$"""{"type":"add","id":"3842888790","title":"Flensed","url":"{{Item}}"}""");
        await WaitUntilIdle(browser);

        await Assert.That(_builder.Guard.Requests).IsEquivalentTo([Operation.AddFromWorkshop]);
        await Assert.That(_builder.AddToQueue.Inputs.Single().Single())
            .IsEqualTo(new ClassifiedInput(Item, ModInputKind.Workshop, WorkshopId: 3842888790));
        await Assert.That(browser.Notice).IsEqualTo("Added 1 to the queue.");
    }

    [Test]
    public async Task ASecondAddBadge_WhileTheFirstIsRunning_WaitsItsTurn_InsteadOfBeingLost()
    {
        var answer = new TaskCompletionSource<GuardDecision>();
        _builder.Guard.PendingAnswer = answer;
        var browser = _builder.Build();
        browser.Open();

        WebView.Post("""{"type":"add","id":"3842888790"}""");
        WebView.Post("""{"type":"add","id":"3732022272"}""");
        await Assert.That(_builder.Guard.Requests).Count().IsEqualTo(1).Because("the second Add waits for the first");
        await Assert.That(browser.IsBusy).IsTrue();

        _builder.Guard.PendingAnswer = null;
        answer.SetResult(GuardDecision.Proceed);
        await WaitUntilIdle(browser);

        await Assert.That(_builder.AddToQueue.Inputs.Select(inputs => inputs.Single().WorkshopId))
            .IsEquivalentTo([(ulong?)3842888790, 3732022272], CollectionOrdering.Matching);
        await Assert.That(browser.IsBusy).IsFalse();
    }

    [Test]
    public async Task AnAddBadgeWithoutAValidId_IsIgnored()
    {
        var browser = _builder.Build();
        browser.Open();

        WebView.Post("""{"type":"add","id":"12345"}""");

        await Assert.That(_builder.Guard.Requests).IsEmpty();
        await Assert.That(_builder.AddToQueue.Inputs).IsEmpty();
    }

    [Test]
    public async Task AnAddBadgeWhenTheGuardRefuses_QueuesNothing()
    {
        _builder.Guard.Decision = GuardDecision.Refused;
        var browser = _builder.Build();
        browser.Open();

        WebView.Post("""{"type":"add","id":"3842888790"}""");
        await WaitUntilIdle(browser);

        await Assert.That(_builder.AddToQueue.Inputs).IsEmpty();
    }

    [Test]
    public async Task AQueuedBadge_RemovesTheItemFromTheQueue()
    {
        _builder.Queue.With(
            new QueueEntry(new WorkshopModSource(3842888790), "Flensed", null, DateTimeOffset.UnixEpoch),
            new QueueEntry(new WorkshopModSource(3732022272), "Augments", null, DateTimeOffset.UnixEpoch));
        var browser = _builder.Build();
        browser.Open();

        WebView.Post("""{"type":"remove","id":"3842888790"}""");

        await Assert.That(_builder.Queue.Entries.Select(entry => entry.WorkshopId)).IsEquivalentTo([(ulong?)3732022272]);
        await Assert.That(browser.Notice).Contains("3842888790");
    }

    [Test]
    public async Task TheToolbarAdd_OffersTheRequiredItemsThePageReported()
    {
        _builder.AddToQueue.Notice = "Added.";
        _builder.AddToQueue.AddedEntries.Add(Entry(3842888790, "Flensed"));
        _builder.Installed.With(3732022272);
        _builder.Dialogs.Answer(true);
        var browser = _builder.Build();
        browser.Open();
        WebView.Follow(new Uri(Item));
        WebView.Post(
            """{"type":"required","id":"3842888790","required":[{"id":"3732022272","title":"Visible Augments"},{"id":"3776322157","title":"Squad"}]}""");

        await browser.AddToQueueCommand.ExecuteAsync(null);

        await Assert.That(_builder.Requirements.Requests).IsEmpty();
        await Assert.That(_builder.Dialogs.Shown.Single().Message!).Contains("Flensed needs");
        await Assert.That(_builder.Dialogs.Shown.Single().Message!).Contains("Squad (3776322157)");
        await Assert.That(_builder.AddToQueue.Inputs.Count).IsEqualTo(2);
        await Assert.That(_builder.AddToQueue.Inputs[1].Single().WorkshopId).IsEqualTo(3776322157UL);
        await Assert.That(browser.Notice).IsEqualTo("Added. Added.");
    }

    [Test]
    public async Task AnItemAlreadyQueued_IsStillOfferedThePagesList()
    {
        _builder.Queue.With(Entry(3842888790, "Flensed"));
        _builder.Dialogs.Answer(false);
        var browser = _builder.Build();
        browser.Open();
        WebView.Follow(new Uri(Item));
        WebView.Post("""{"type":"required","id":"3842888790","required":[{"id":"3776322157","title":"Squad"}]}""");

        await browser.AddToQueueCommand.ExecuteAsync(null);

        await Assert.That(_builder.Dialogs.Shown.Single().Message!).Contains("Squad (3776322157)");
    }

    [Test]
    public async Task ATilesItem_WithoutAPageSeen_IsCheckedOverHttp()
    {
        _builder.AddToQueue.Notice = "Added.";
        _builder.AddToQueue.AddedEntries.Add(Entry(3842888790, "Flensed"));
        _builder.Requirements.With(3842888790, new WorkshopRequiredItem(3776322157, "Squad"));
        _builder.Dialogs.Answer(false);
        var browser = _builder.Build();
        browser.Open();

        WebView.Post($$"""{"type":"add","id":"3842888790","title":"Flensed","url":"{{Item}}"}""");
        await WaitUntilIdle(browser);

        await Assert.That(_builder.Requirements.Requests.Single()).IsEquivalentTo([3842888790UL]);
        await Assert.That(_builder.Dialogs.Shown.Single().Message!).Contains("Squad (3776322157)");
    }

    [Test]
    public async Task WithoutReportedRequiredItems_NothingIsOffered()
    {
        var browser = _builder.Build();
        browser.Open();
        WebView.Follow(new Uri(Item));

        await browser.AddToQueueCommand.ExecuteAsync(null);

        await Assert.That(_builder.Dialogs.Shown).IsEmpty();
        await Assert.That(_builder.AddToQueue.Inputs.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ACompletedNavigation_RunsThePageScript()
    {
        _builder.Script.Script = "/* workshop.js */";
        var browser = _builder.Build();
        browser.Open();

        await Assert.That(WebView.Scripts).Contains("/* workshop.js */");
        await Assert.That(WebView.Scripts[WebView.Scripts.Count - 1]).Contains("qmmSetState");
    }

    [Test]
    public async Task AHistoryApiAddressChange_RunsThePageScriptAgain()
    {
        _builder.Script.Script = "/* workshop.js */";
        var browser = _builder.Build();
        browser.Open();
        var before = _builder.Script.Reads;

        WebView.Post($$"""{"type":"url","url":"{{Item}}"}""");

        await Assert.That(_builder.Script.Reads).IsEqualTo(before + 1);
        await Assert.That(browser.Page.ItemId).IsEqualTo(3842888790UL);
    }

    [Test]
    public async Task WithoutTheScriptFile_TheBrowserStillWorks()
    {
        var browser = _builder.Build();
        browser.Open();
        WebView.Follow(new Uri(Hub));
        WebView.Follow(new Uri(Item));

        await browser.AddToQueueCommand.ExecuteAsync(null);

        await Assert.That(WebView.Scripts.Any(script => script.Contains("qmmSetState", StringComparison.Ordinal))).IsFalse();
        await Assert.That(_builder.AddToQueue.Inputs.Single().Single().WorkshopId).IsEqualTo(3842888790UL);
    }

    // The page's messages start the add without awaiting it; the fakes complete synchronously, so it is done once the
    // view model is no longer busy.
    private static async Task WaitUntilIdle(WorkshopBrowserViewModel browser)
    {
        for (var i = 0; i < 100 && browser.IsBusy; i++)
        {
            await Task.Delay(10);
        }
    }

    private static QueueEntry Entry(ulong id, string title) =>
        new(new WorkshopModSource(id), title, null, DateTimeOffset.UnixEpoch);
}