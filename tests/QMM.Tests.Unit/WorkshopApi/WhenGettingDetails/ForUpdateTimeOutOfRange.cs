using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenGettingDetails;

public class ForUpdateTimeOutOfRange : WorkshopApiTestBase
{
    [Test]
    [Arguments(long.MaxValue)]
    [Arguments(long.MinValue)]
    public async Task TheItemIsStillMapped_WithTheTimeClamped(long timeUpdated)
    {
        var item = Item(3348894966);
        item["time_updated"] = timeUpdated;
        var client = Client(_ => Json(Details(item)));

        var result = await client.GetDetailsAsync([3348894966]);

        var lookup = result.Value!.Single();
        await Assert.That(lookup.Status).IsEqualTo(WorkshopItemStatus.Ok);
        await Assert.That(lookup.Details!.TimeUpdated)
            .IsEqualTo(timeUpdated > 0 ? DateTimeOffset.MaxValue.AddTicks(-(DateTimeOffset.MaxValue.Ticks % TimeSpan.TicksPerSecond)) : DateTimeOffset.MinValue);
    }
}