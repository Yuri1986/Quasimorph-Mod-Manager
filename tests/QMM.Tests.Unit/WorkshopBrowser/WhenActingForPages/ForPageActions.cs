using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Services;
using QMM.Core.Http.Services;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenActingForPages;

/// <summary>
/// Spec "Workshop browser" and "In-page badges": the page actions do what the page's messages ask, hand the pages'
/// required items to each Add, forget them when the window closes, and open other sites in the system browser.
/// </summary>
public class ForPageActions
{
    private const string Item = "https://steamcommunity.com/sharedfiles/filedetails/?id=3842888790";

    private readonly IWorkshopAddQueue _adds = Substitute.For<IWorkshopAddQueue>();
    private readonly FakeDownloadQueue _queue = new();
    private readonly RecordingPageOpener _pages = new();
    private readonly FakeLogger<WorkshopPageActions> _logger = new();
    private readonly FakeLogger<WorkshopScriptRunner> _runnerLogger = new();
    private readonly IWorkshopBrowserPage _page = Substitute.For<IWorkshopBrowserPage>();

    [Test]
    public async Task AnAddMessage_AddsTheItemFromItsPage_WithTheRequiredItemsThePagesListed()
    {
        var actions = CreateActions();
        actions.Handle("""{"type":"required","id":"3842888790","required":[{"id":"3776322157","title":"Squad"}]}""", _page);

        actions.Handle($$"""{"type":"add","id":"3842888790","url":"{{Item}}"}""", _page);

        await _adds.Received(1).AddAsync(
            3842888790,
            new Uri(Item),
            Arg.Is<IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>>>(required =>
                required[3842888790].Single().Id == 3776322157),
            Arg.Any<Action<string?>>());
    }

    [Test]
    public async Task AnAdd_ShowsItsNotice()
    {
        _adds.AddAsync(Arg.Any<ulong>(), Arg.Any<Uri?>(), Arg.Any<IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>>>(), Arg.Do<Action<string?>>(show => show("Added 1 to the queue.")))
            .Returns(Task.CompletedTask);
        var actions = CreateActions();

        await actions.AddAsync(3842888790, null, _page);

        _page.Received(1).ShowNotice("Added 1 to the queue.");
        await Assert.That(_page.ReceivedCalls()).Count().IsEqualTo(1);
    }

    [Test]
    public async Task AfterForget_AnAddGetsNoRequiredItems_AndAnEarlierAddShowsNoNotice()
    {
        Action<string?>? earlierNotice = null;
        _adds.AddAsync(Arg.Any<ulong>(), Arg.Any<Uri?>(), Arg.Any<IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>>>(), Arg.Do<Action<string?>>(show => earlierNotice ??= show))
            .Returns(Task.CompletedTask);
        var actions = CreateActions();
        actions.Handle("""{"type":"required","id":"3842888790","required":[{"id":"3776322157","title":"Squad"}]}""", _page);
        await actions.AddAsync(3842888790, null, _page);

        actions.Forget();
        earlierNotice!("Added 1 to the queue.");
        await actions.AddAsync(3842888790, null, _page);

        _page.DidNotReceive().ShowNotice(Arg.Any<string?>());
        await _adds.Received(1).AddAsync(
            3842888790,
            null,
            Arg.Is<IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>>>(required => required.Count == 0),
            Arg.Any<Action<string?>>());
    }

    [Test]
    public async Task ARemoveMessage_TakesTheItemOffTheQueue_AndShowsANotice()
    {
        _queue.With(new QueueEntry(new WorkshopModSource(3842888790), "Mod", null, DateTimeOffset.UnixEpoch));
        var actions = CreateActions();

        actions.Handle("""{"type":"remove","id":"3842888790"}""", _page);

        await Assert.That(_queue.Entries).IsEmpty();
        _page.Received(1).ShowNotice("Removed Workshop item 3842888790 from the queue.");
    }

    [Test]
    public async Task AnAddressChange_IsShownOnThePage()
    {
        var actions = CreateActions();

        actions.Handle($$"""{"type":"url","url":"{{Item}}"}""", _page);

        _page.Received(1).ShowPage(new Uri(Item));
        await Assert.That(_page.ReceivedCalls()).Count().IsEqualTo(1);
    }

    [Test]
    public async Task AnotherSite_OpensInTheSystemBrowser_AndIsLogged()
    {
        var actions = CreateActions();

        actions.OpenExternally(new Uri("https://example.com/page"), _page);

        await Assert.That(_pages.Opened).IsEquivalentTo([new Uri("https://example.com/page")]);
        _page.Received(1).ShowNotice("Opened example.com in your web browser; only steamcommunity.com opens here.");
        await Assert.That(_logger.Collector.GetSnapshot().Single().Level).IsEqualTo(LogLevel.Information);
    }

    [Test]
    public async Task AFailedAdd_IsLoggedAsAnError()
    {
        var failure = new InvalidOperationException("guard broke");
        _adds.AddAsync(Arg.Any<ulong>(), Arg.Any<Uri?>(), Arg.Any<IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>>>(), Arg.Any<Action<string?>>())
            .Returns(Task.FromException(failure));
        var actions = CreateActions();

        actions.Handle("""{"type":"add","id":"3842888790"}""", _page);

        var error = _runnerLogger.Collector.GetSnapshot().Single();
        await Assert.That(error.Level).IsEqualTo(LogLevel.Error);
        await Assert.That(error.Exception).IsSameReferenceAs(failure);
        await Assert.That(error.Message).IsEqualTo("The Workshop browser couldn't add a Workshop item to the queue");
    }

    [Test]
    public async Task TheBusyState_IsTheAddQueues()
    {
        var actions = CreateActions();
        var raised = 0;
        actions.IsBusyChanged += (_, _) => raised++;
        _adds.IsBusy.Returns(true);

        _adds.IsBusyChanged += Raise.Event();

        await Assert.That(actions.IsBusy).IsTrue();
        await Assert.That(raised).IsEqualTo(1);
    }

    private WorkshopPageActions CreateActions() =>
        new(
            new WorkshopPageMessageHandler(
                new WorkshopPageMessageParser(new WorkshopUrls(new QueryStringReader())),
                new WorkshopNavigationPolicy(new WorkshopUrls(new QueryStringReader())),
                NullLogger<WorkshopPageMessageHandler>.Instance),
            _adds,
            _queue,
            _pages,
            new WorkshopScriptRunner(_runnerLogger),
            _logger);
}