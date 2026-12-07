using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenGivingRejectionReason;

public class ForItemStatuses
{
    [Test]
    public async Task AnItemOfAnotherGame_IsNotAQuasimorphItem()
    {
        var lookup = new WorkshopItemLookup(1, WorkshopItemStatus.WrongApp, null, 42);

        await Assert.That(lookup.RejectionReason).IsEqualTo(WorkshopItemLookup.WrongAppReason);
    }

    [Test]
    public async Task ABannedItem_GivesSteamsReason()
    {
        var lookup = new WorkshopItemLookup(1, WorkshopItemStatus.Banned, null, null, "Spam");

        await Assert.That(lookup.RejectionReason).IsEqualTo("is banned on the Workshop (Steam: Spam)");
    }

    [Test]
    [Arguments(WorkshopItemStatus.Ok)]
    [Arguments(WorkshopItemStatus.Unavailable)]
    public async Task AnyOtherStatus_LeavesTheReasonToTheCaller(WorkshopItemStatus status)
    {
        var lookup = new WorkshopItemLookup(1, status, null, null);

        await Assert.That(lookup.RejectionReason).IsNull();
    }
}