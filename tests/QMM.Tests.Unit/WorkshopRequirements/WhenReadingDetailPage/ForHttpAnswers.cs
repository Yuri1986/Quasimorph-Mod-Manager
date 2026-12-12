using System.Net;
using System.Text;
using System.Text.RegularExpressions;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.Core.Http.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopRequirements.Abstractions;
using QMM.Core.WorkshopRequirements.Models;
using QMM.Core.WorkshopRequirements.Services;
using QMM.Tests.Common.Http.Services;

namespace QMM.Tests.Unit.WorkshopRequirements.WhenReadingDetailPage;

public class ForHttpAnswers
{
    private const ulong Id = 3842888790;

    private static readonly WorkshopRequirementsOptions Options = new();

    private static WorkshopRequiredItemsClient Client(StubHttpMessageHandler http) =>
        new(
            new HttpRequestTimeout(new StubHttpClientFactory(http), TimeProvider.System),
            new WorkshopRequiredItemsPageParser(new WorkshopUrls(new QueryStringReader()), new WorkshopAddresses()),
            new WorkshopAddresses(),
            Options,
            NullLogger<WorkshopRequiredItemsClient>.Instance);

    private static HttpResponseMessage Html(string html, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(html, Encoding.UTF8, "text/html") };

    [Test]
    public async Task ThePageIsAskedForInEnglish_WithABrowserUserAgent()
    {
        var http = new StubHttpMessageHandler(_ => Html("""<a id="SubscribeItemBtn"></a>"""));

        var lookup = await Client(http).GetAsync(Id);

        var request = http.Requests.Single();
        await Assert.That(request.RequestUri).IsEqualTo(new Uri("https://steamcommunity.com/sharedfiles/filedetails/?id=3842888790"));
        await Assert.That(request.Headers.UserAgent.ToString()).IsEqualTo(Options.BrowserUserAgent);
        await Assert.That(request.Headers.AcceptLanguage.ToString()).IsEqualTo("en-US");
        await Assert.That(lookup.Status).IsEqualTo(WorkshopRequiredItemsStatus.Found);
    }

    [Test]
    public async Task Http429_IsRateLimited()
    {
        var lookup = await Client(new StubHttpMessageHandler(_ => Html(string.Empty, HttpStatusCode.TooManyRequests))).GetAsync(Id);

        await Assert.That(lookup.Status).IsEqualTo(WorkshopRequiredItemsStatus.RateLimited);
    }

    [Test]
    public async Task AnotherHttpError_IsUnknown()
    {
        var lookup = await Client(new StubHttpMessageHandler(_ => Html(string.Empty, HttpStatusCode.BadGateway))).GetAsync(Id);

        await Assert.That(lookup.Status).IsEqualTo(WorkshopRequiredItemsStatus.Unknown);
        await Assert.That(lookup.Error).IsEqualTo("Steam answered HTTP 502.");
    }

    [Test]
    public async Task ANetworkError_IsUnknown_NotAnException()
    {
        var http = new StubHttpMessageHandler((_, _) => throw new HttpRequestException("offline"));

        var lookup = await Client(http).GetAsync(Id);

        await Assert.That(lookup.Status).IsEqualTo(WorkshopRequiredItemsStatus.Unknown);
        await Assert.That(lookup.Error).Contains("offline");
    }

    [Test]
    public async Task AParserTimeout_IsUnknown_NotAnException()
    {
        var parser = Substitute.For<IWorkshopRequiredItemsPageParser>();
        parser.Parse(Arg.Any<ulong>(), Arg.Any<string>()).Returns(_ => throw new RegexMatchTimeoutException());
        var logger = new FakeLogger<WorkshopRequiredItemsClient>();
        var http = new StubHttpMessageHandler(_ => Html("""<a id="SubscribeItemBtn"></a>"""));
        var client = new WorkshopRequiredItemsClient(new HttpRequestTimeout(new StubHttpClientFactory(http), TimeProvider.System), parser, new WorkshopAddresses(), Options, logger);

        var lookup = await client.GetAsync(Id);

        await Assert.That(lookup.Status).IsEqualTo(WorkshopRequiredItemsStatus.Unknown);
        await Assert.That(lookup.Error).IsEqualTo("Steam's page took too long to read.");
        await Assert.That(logger.Collector.Count).IsEqualTo(1);
        await Assert.That(logger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }

    [Test]
    public async Task TheCallersCancellation_Throws()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var http = new StubHttpMessageHandler(async (_, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return Html(string.Empty);
        });

        await Assert.That(() => Client(http).GetAsync(Id, cancellation.Token)).Throws<OperationCanceledException>();
    }
}