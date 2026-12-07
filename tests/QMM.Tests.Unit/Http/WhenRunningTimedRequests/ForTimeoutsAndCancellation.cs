using System.Net;

using Microsoft.Extensions.Time.Testing;

using QMM.Core.Http.Exceptions;
using QMM.Core.Http.Models;
using QMM.Core.Http.Services;
using QMM.Tests.Common.Http.Services;

namespace QMM.Tests.Unit.Http.WhenRunningTimedRequests;

public class ForTimeoutsAndCancellation
{
    private static readonly Uri Address = new("https://example.invalid/");

    // Never answers; only a cancelled token ends the request.
    private static StubHttpMessageHandler Hanging() =>
        new(async (_, token) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

    [Test]
    public async Task ARequestInTime_ReturnsItsValue_OnAFreshNamedClientWithoutItsOwnTimeout()
    {
        var factory = new StubHttpClientFactory(new StubHttpMessageHandler());
        var runner = new HttpRequestTimeout(factory, TimeProvider.System);
        TimeSpan? clientTimeout = null;

        var status = await runner.RunAsync(
            TimeSpan.FromSeconds(30),
            async (client, token) =>
            {
                clientTimeout = client.Timeout;
                using var response = await client.GetAsync(Address, token);
                return response.StatusCode;
            },
            CancellationToken.None);

        await Assert.That(status).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(clientTimeout).IsEqualTo(Timeout.InfiniteTimeSpan);
        await Assert.That(factory.CreatedNames).IsEquivalentTo([HttpClientNames.Default]);
    }

    [Test]
    public async Task ARequestPastItsTimeout_ThrowsTheTimeoutException()
    {
        var runner = new HttpRequestTimeout(new StubHttpClientFactory(Hanging()), TimeProvider.System);

        var exception = await Assert.ThrowsAsync<HttpRequestTimedOutException>(() => runner.RunAsync(
            TimeSpan.FromMilliseconds(50),
            (client, token) => client.GetAsync(Address, token),
            CancellationToken.None));

        await Assert.That(exception!.Timeout).IsEqualTo(TimeSpan.FromMilliseconds(50));
    }

    [Test]
    public async Task TheTimeout_IsTimedByTheTimeProvider()
    {
        var time = new FakeTimeProvider();
        var runner = new HttpRequestTimeout(new StubHttpClientFactory(Hanging()), time);

        var request = runner.RunAsync(
            TimeSpan.FromSeconds(30),
            (client, token) => client.GetAsync(Address, token),
            CancellationToken.None);
        var stillRunning = !request.IsCompleted;
        time.Advance(TimeSpan.FromSeconds(30));

        await Assert.ThrowsAsync<HttpRequestTimedOutException>(() => request);
        await Assert.That(stillRunning).IsTrue();
    }

    [Test]
    public async Task ACallersCancellation_StaysACancellation()
    {
        var runner = new HttpRequestTimeout(new StubHttpClientFactory(Hanging()), TimeProvider.System);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(() => runner.RunAsync(
            TimeSpan.FromMinutes(5),
            (client, token) => client.GetAsync(Address, token),
            cancellation.Token));

        await Assert.That(exception).IsNotTypeOf<HttpRequestTimedOutException>();
    }

    [Test]
    public async Task OtherFailures_PassThroughUnchanged()
    {
        var runner = new HttpRequestTimeout(new StubHttpClientFactory(new StubHttpMessageHandler()), TimeProvider.System);

        await Assert.ThrowsAsync<HttpRequestException>(() => runner.RunAsync(
            TimeSpan.FromSeconds(30),
            (_, _) => Task.FromException(new HttpRequestException("offline")),
            CancellationToken.None));
    }
}