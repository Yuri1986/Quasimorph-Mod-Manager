using QMM.Core.Http.Exceptions;
using QMM.Core.Http.Services;
using QMM.Tests.Common.Http.Services;

namespace QMM.Tests.Unit.Http.WhenRunningTimedRequests;

/// <summary>
/// <see cref="Timeout.InfiniteTimeSpan" /> switches the timeout off: only the caller can end the request.
/// </summary>
public class ForAnInfiniteTimeout
{
    [Test]
    public async Task TheRequestsTokenIsNeverCancelledByTheTimeout()
    {
        var runner = new HttpRequestTimeout(new StubHttpClientFactory(new StubHttpMessageHandler()), TimeProvider.System);
        var answer = new TaskCompletionSource<int>();
        CancellationToken requestToken = default;

        var running = runner.RunAsync(
            Timeout.InfiniteTimeSpan,
            (_, token) =>
            {
                requestToken = token;
                return answer.Task;
            },
            CancellationToken.None);
        answer.SetResult(42);

        await Assert.That(await running).IsEqualTo(42);
        await Assert.That(requestToken.IsCancellationRequested).IsFalse();
    }

    [Test]
    public async Task ACallersCancellation_StaysACancellation()
    {
        var runner = new HttpRequestTimeout(new StubHttpClientFactory(new StubHttpMessageHandler()), TimeProvider.System);
        using var cancellation = new CancellationTokenSource();

        var running = runner.RunAsync(
            Timeout.InfiniteTimeSpan,
            async (_, token) =>
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
                return 0;
            },
            cancellation.Token);
        await cancellation.CancelAsync();

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(() => running);
        await Assert.That(exception).IsNotTypeOf<HttpRequestTimedOutException>();
    }
}