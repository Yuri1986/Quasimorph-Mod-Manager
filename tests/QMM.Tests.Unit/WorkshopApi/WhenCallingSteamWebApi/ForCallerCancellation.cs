namespace QMM.Tests.Unit.WorkshopApi.WhenCallingSteamWebApi;

public class ForCallerCancellation : WorkshopApiTestBase
{
    [Test]
    public async Task ThrowsOperationCanceled_WithoutRetrying()
    {
        using var cancellation = new CancellationTokenSource();
        var client = Client(async (_, cancellationToken) =>
        {
            await cancellation.CancelAsync();
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        });

        await Assert.That(() => client.GetDetailsAsync([1], cancellation.Token))
            .Throws<OperationCanceledException>();
        await Assert.That(Handler.Requests.Count).IsEqualTo(1);
    }
}