using System.Net;
using System.Text;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using QMM.Core.Authors.Models;
using QMM.Core.Authors.Services;
using QMM.Core.Http.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Http.Services;

namespace QMM.Tests.Unit.Authors.WhenReadingSteamProfile;

/// <summary>
/// The Steam profile client asks for the profile's XML summary and turns every failure into "no name".
/// </summary>
public class ForSteamAnswers
{
    private const ulong SteamId = 76561197960287930;

    private readonly FakeTimeProvider _time = new();

    private StubHttpMessageHandler _handler = new();

    [Test]
    public async Task ItAsksForTheProfileXml_AndReadsTheName()
    {
        var client = Client(_ => Xml("<profile><steamID>Rabscuttle</steamID></profile>"));

        var name = await client.GetPersonaNameAsync(SteamId);

        await Assert.That(name).IsEqualTo("Rabscuttle");
        await Assert.That(_handler.Requests.Single().RequestUri!.AbsoluteUri)
            .IsEqualTo("https://steamcommunity.com/profiles/76561197960287930/?xml=1");
        await Assert.That(_handler.Requests.Single().Method).IsEqualTo(HttpMethod.Get);
    }

    [Test]
    [Arguments(HttpStatusCode.NotFound)]
    [Arguments(HttpStatusCode.TooManyRequests)]
    [Arguments(HttpStatusCode.InternalServerError)]
    public async Task AnHttpError_GivesNoName(HttpStatusCode status)
    {
        var client = Client(_ => new HttpResponseMessage(status));

        await Assert.That(await client.GetPersonaNameAsync(SteamId)).IsNull();
    }

    [Test]
    public async Task ANetworkError_GivesNoName()
    {
        var client = Client(_ => throw new HttpRequestException("No route to host"));

        await Assert.That(await client.GetPersonaNameAsync(SteamId)).IsNull();
    }

    [Test]
    public async Task ATimeout_GivesNoName()
    {
        using var requestStarted = new SemaphoreSlim(0);
        var timeout = TimeSpan.FromSeconds(5);
        var client = Client(
            async (_, token) =>
            {
                requestStarted.Release();
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
                return new HttpResponseMessage(HttpStatusCode.OK);
            },
            timeout);

        var name = client.GetPersonaNameAsync(SteamId);
        await Assert.That(await requestStarted.WaitAsync(TimeSpan.FromSeconds(10))).IsTrue();
        _time.Advance(timeout);

        await Assert.That(await name).IsNull();
    }

    [Test]
    public async Task TheCallersCancellation_IsNotSwallowed()
    {
        var client = Client(_ => Xml("<profile><steamID>Rabscuttle</steamID></profile>"));
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.That(async () => await client.GetPersonaNameAsync(SteamId, cancelled.Token))
            .Throws<OperationCanceledException>();
    }

    private SteamProfileClient Client(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        Client((request, _) => Task.FromResult(respond(request)), TimeSpan.FromSeconds(30));

    private SteamProfileClient Client(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond,
        TimeSpan timeout)
    {
        _handler = new StubHttpMessageHandler(respond);
        return new SteamProfileClient(
            new HttpRequestTimeout(new StubHttpClientFactory(_handler), _time),
            new SteamProfileParser(),
            new WorkshopAddresses(),
            new ModAuthorOptions { ProfileTimeout = timeout },
            NullLogger<SteamProfileClient>.Instance);
    }

    private static HttpResponseMessage Xml(string xml) =>
        new(HttpStatusCode.OK) { Content = new StringContent(xml, Encoding.UTF8, "text/xml") };
}