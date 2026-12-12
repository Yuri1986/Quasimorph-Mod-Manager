using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.WorkshopApi.WhenDecidingInstallability;

public class ForItemStatuses
{
    private static readonly WorkshopItemDetails Details = new(1, "Mod", new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));

    [Test]
    public async Task AnOkItemWithDetails_IsInstallable()
    {
        var lookup = new WorkshopItemLookup(1, WorkshopItemStatus.Ok, Details, 2059170);

        await Assert.That(lookup.InstallableDetails).IsEqualTo(Details);
    }

    [Test]
    [Arguments(WorkshopItemStatus.Banned)]
    [Arguments(WorkshopItemStatus.WrongApp)]
    public async Task ARejectedItem_IsNotInstallableEvenWithDetails(WorkshopItemStatus status)
    {
        var lookup = new WorkshopItemLookup(1, status, Details, 42);

        await Assert.That(lookup.InstallableDetails).IsNull();
    }

    [Test]
    public async Task ARejectedItem_GivesItsRejectionReason()
    {
        var lookup = new WorkshopItemLookup(1, WorkshopItemStatus.WrongApp, null, 42);

        await Assert.That(lookup.RejectionOrUnavailableReason).IsEqualTo(WorkshopItemLookup.WrongAppReason);
    }

    [Test]
    [Arguments(WorkshopItemStatus.Ok)]
    [Arguments(WorkshopItemStatus.Unavailable)]
    public async Task AnyOtherItem_IsUnavailable(WorkshopItemStatus status)
    {
        var lookup = new WorkshopItemLookup(1, status, null, null);

        await Assert.That(lookup.RejectionOrUnavailableReason).IsEqualTo(WorkshopItemLookup.UnavailableReason);
    }
}