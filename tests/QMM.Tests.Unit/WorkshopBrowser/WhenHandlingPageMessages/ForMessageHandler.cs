using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Services;
using QMM.Core.Http.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenHandlingPageMessages;

/// <summary>
/// <see cref="WorkshopPageMessageHandler" />: each page message reaches the browser through its sink, after the
/// navigation restriction.
/// </summary>
public class ForMessageHandler
{
    private const string Item = "https://steamcommunity.com/sharedfiles/filedetails/?id=3842888790";

    private readonly IWorkshopPageMessageSink _sink = Substitute.For<IWorkshopPageMessageSink>();
    private readonly FakeLogger<WorkshopPageMessageHandler> _logger = new();

    [Test]
    public async Task AUrlChange_ShowsTheNewPage()
    {
        Build().Handle($$"""{"type":"url","url":"{{Item}}"}""", _sink);

        _sink.Received(1).ShowPage(new Uri(Item));
        await Assert.That(_sink.ReceivedCalls()).Count().IsEqualTo(1);
    }

    [Test]
    public async Task AUrlChangeToAnotherSite_DoesNothing()
    {
        Build().Handle("""{"type":"url","url":"https://example.com/"}""", _sink);

        await Assert.That(_sink.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task AnAdd_AddsTheItemWithItsPage()
    {
        Build().Handle($$"""{"type":"add","id":"3842888790","url":"{{Item}}"}""", _sink);

        _sink.Received(1).Add(3842888790, new Uri(Item));
        await Assert.That(_sink.ReceivedCalls()).Count().IsEqualTo(1);
    }

    [Test]
    public async Task AnAddFromAnotherSite_AddsTheItemWithoutAPage()
    {
        Build().Handle("""{"type":"add","id":"3842888790","url":"https://example.com/"}""", _sink);

        _sink.Received(1).Add(3842888790, null);
        await Assert.That(_sink.ReceivedCalls()).Count().IsEqualTo(1);
    }

    [Test]
    public async Task ARemove_RemovesTheItem()
    {
        Build().Handle("""{"type":"remove","id":"3842888790"}""", _sink);

        _sink.Received(1).Remove(3842888790);
        await Assert.That(_sink.ReceivedCalls()).Count().IsEqualTo(1);
    }

    [Test]
    public async Task RequiredItems_AreRemembered()
    {
        Build().Handle(
            """{"type":"required","id":"3842888790","required":[{"id":"3732022272","title":"Augments"}]}""",
            _sink);

        _sink.Received(1).RememberRequired(
            3842888790,
            Arg.Is<IReadOnlyList<WorkshopRequiredItem>>(items =>
                items.SequenceEqual(new[] { new WorkshopRequiredItem(3732022272, "Augments") })));
        await Assert.That(_sink.ReceivedCalls()).Count().IsEqualTo(1);
    }

    [Test]
    public async Task NoTiles_IsLoggedAsAWarning()
    {
        Build().Handle("""{"type":"notiles","url":"https://steamcommunity.com/app/2059170/workshop/"}""", _sink);

        var warning = _logger.Collector.GetSnapshot().Single();
        await Assert.That(warning.Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(_sink.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task AScriptError_IsLoggedAsAWarningWithItsText()
    {
        Build().Handle(
            """{"type":"error","url":"https://steamcommunity.com/app/2059170/workshop/","error":"tile is null"}""",
            _sink);

        var warning = _logger.Collector.GetSnapshot().Single();
        await Assert.That(warning.Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(warning.Message).Contains("tile is null");
        await Assert.That(warning.Message).Contains("https://steamcommunity.com/app/2059170/workshop/");
        await Assert.That(_sink.ReceivedCalls()).IsEmpty();
    }

    [Test]
    [Arguments(null)]
    [Arguments("not json")]
    [Arguments("""{"type":"unknown"}""")]
    public async Task AnUnknownMessage_DoesNothing(string? body)
    {
        Build().Handle(body, _sink);

        await Assert.That(_sink.ReceivedCalls()).IsEmpty();
        await Assert.That(_logger.Collector.GetSnapshot()).IsEmpty();
    }

    private WorkshopPageMessageHandler Build() =>
        new(
            new WorkshopPageMessageParser(new WorkshopUrls(new QueryStringReader())),
            new WorkshopNavigationPolicy(new WorkshopUrls(new QueryStringReader())),
            _logger);
}