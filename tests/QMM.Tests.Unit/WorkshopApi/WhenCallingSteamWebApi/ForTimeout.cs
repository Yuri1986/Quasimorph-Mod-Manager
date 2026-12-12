using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenCallingSteamWebApi;

public class ForTimeout : WorkshopApiTestBase
{
    [Test]
    public async Task IsRetriedOnce_ThenReportedAsTimeout()
    {
        using var requestStarted = new SemaphoreSlim(0);
        var client = Client(async (_, cancellationToken) =>
        {
            requestStarted.Release();
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        });

        var call = client.GetDetailsAsync([1]);
        await TimeOutTheRunningRequestAsync(requestStarted);
        await TimeOutTheRunningRequestAsync(requestStarted);
        var result = await call;

        await Assert.That(result.IsSuccess).IsFalse();
        await Assert.That(result.Error!.Kind).IsEqualTo(WorkshopApiErrorKind.Timeout);
        await Assert.That(Handler.Requests.Count).IsEqualTo(2);
    }

    [Test]
    public async Task ThatRecoversOnTheRetry_Succeeds()
    {
        using var requestStarted = new SemaphoreSlim(0);
        var calls = 0;
        var client = Client(async (request, cancellationToken) =>
        {
            if (++calls == 1)
            {
                requestStarted.Release();
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return await AnswerOkForEveryIdAsync(request, cancellationToken);
        });

        var call = client.GetDetailsAsync([1]);
        await TimeOutTheRunningRequestAsync(requestStarted);
        var result = await call;

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(Handler.Requests.Count).IsEqualTo(2);
    }

    private async Task TimeOutTheRunningRequestAsync(SemaphoreSlim requestStarted)
    {
        await Assert.That(await requestStarted.WaitAsync(TimeSpan.FromSeconds(10))).IsTrue();
        Time.Advance(RequestTimeout);
    }
}