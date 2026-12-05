using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenCallingSteamWebApi;

public class ForTimeout : WorkshopApiTestBase
{
    protected override TimeSpan RequestTimeout => TimeSpan.FromMilliseconds(200);

    [Test]
    public async Task IsRetriedOnce_ThenReportedAsTimeout()
    {
        var client = Client(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        });

        var result = await client.GetDetailsAsync([1]);

        await Assert.That(result.IsSuccess).IsFalse();
        await Assert.That(result.Error!.Kind).IsEqualTo(WorkshopApiErrorKind.Timeout);
        await Assert.That(Handler.Requests.Count).IsEqualTo(2);
    }

    [Test]
    public async Task ThatRecoversOnTheRetry_Succeeds()
    {
        var calls = 0;
        var client = Client(async (request, cancellationToken) =>
        {
            if (++calls == 1)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return await AnswerOkForEveryIdAsync(request, cancellationToken);
        });

        var result = await client.GetDetailsAsync([1]);

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(Handler.Requests.Count).IsEqualTo(2);
    }
}