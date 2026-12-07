using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingDetails;

public class ForBatchSizeBelowOne : WorkshopApiTestBase
{
    protected override int MaxBatchSize => 0;

    [Test]
    public async Task EachIdIsSentOnItsOwn()
    {
        var result = await ClientAnsweringOkForEveryId().GetDetailsAsync([7, 8]);

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(Handler.Requests.Count).IsEqualTo(2);
        await Assert.That(result.Value!.All(l => l.Status == WorkshopItemStatus.Ok)).IsTrue();
    }
}