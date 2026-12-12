using QMM.Core.Http.Exceptions;
using QMM.Core.Http.Models;
using QMM.Core.Http.Services;
using QMM.Tests.Common.Http.Services;

namespace QMM.Tests.Unit.Http.WhenRunningTimedRequests;

/// <summary>
/// The overload for requests without a result behaves like the generic one.
/// </summary>
public class ForTheOverloadWithoutAValue
{
    [Test]
    public async Task ARequestInTime_RunsOnAFreshNamedClientWithoutItsOwnTimeout()
    {
        var factory = new StubHttpClientFactory(new StubHttpMessageHandler());
        var runner = new HttpRequestTimeout(factory, TimeProvider.System);
        TimeSpan? clientTimeout = null;

        await runner.RunAsync(
            TimeSpan.FromSeconds(30),
            (client, _) =>
            {
                clientTimeout = client.Timeout;
                return Task.CompletedTask;
            },
            CancellationToken.None);

        await Assert.That(clientTimeout).IsEqualTo(Timeout.InfiniteTimeSpan);
        await Assert.That(factory.CreatedNames).IsEquivalentTo([HttpClientNames.Default]);
    }

    [Test]
    public async Task ACancellationTheCallerDidNotAskFor_IsATimeout()
    {
        var runner = new HttpRequestTimeout(new StubHttpClientFactory(new StubHttpMessageHandler()), TimeProvider.System);

        var exception = await Assert.ThrowsAsync<HttpRequestTimedOutException>(() => runner.RunAsync(
            TimeSpan.FromSeconds(30),
            (_, _) => Task.FromException(new TaskCanceledException("The handler gave up.")),
            CancellationToken.None));

        await Assert.That(exception!.Message).IsEqualTo("The request didn't finish within 00:00:30.");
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