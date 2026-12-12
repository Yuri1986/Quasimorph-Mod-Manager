using QMM.Core.Workshop.Models;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.Workshop.WhenPlanningInstalls;

public class ForSteamAnswers
{
    private const ulong Id = 1000001;
    private const string Missing = "It is gone.";

    private static readonly WorkshopItemDetails Details = new(Id, "Title", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    private readonly WorkshopInstallPlanner _planner = new();

    [Test]
    public async Task AnItemForQuasimorph_GetsAnInstallRequestWithItsDetails()
    {
        var plan = _planner.Plan(Id, "Mod", new WorkshopItemLookup(Id, WorkshopItemStatus.Ok, Details), Missing);

        await Assert.That(plan).IsEqualTo(new WorkshopInstallAccepted(new WorkshopInstallRequest(Id, "Mod", Details)));
    }

    [Test]
    public async Task AnItemOfAnotherGame_GetsTheWrongAppReason()
    {
        var plan = _planner.Plan(Id, "Mod", new WorkshopItemLookup(Id, WorkshopItemStatus.WrongApp, null), Missing);

        await Assert.That(plan).IsEqualTo(new WorkshopInstallRejected("It isn't a Quasimorph item."));
    }

    [Test]
    public async Task ABannedItem_GetsTheBanReason()
    {
        var plan = _planner.Plan(
            Id,
            "Mod",
            new WorkshopItemLookup(Id, WorkshopItemStatus.Banned, Details, "Copyright"),
            Missing);

        await Assert.That(plan).IsEqualTo(new WorkshopInstallRejected("It is banned on the Workshop (Steam: Copyright)."));
    }

    [Test]
    public async Task AnItemSteamDidntReturn_GetsTheCallersReason()
    {
        await Assert.That(_planner.Plan(Id, "Mod", null, Missing)).IsEqualTo(new WorkshopInstallRejected(Missing));
        await Assert.That(_planner.Plan(Id, "Mod", new WorkshopItemLookup(Id, WorkshopItemStatus.Unavailable, null), Missing))
            .IsEqualTo(new WorkshopInstallRejected(Missing));
    }

    [Test]
    public async Task AnOkAnswerWithoutDetails_GetsTheCallersReason_AndNoRequest()
    {
        var plan = _planner.Plan(Id, "Mod", new WorkshopItemLookup(Id, WorkshopItemStatus.Ok, null), Missing);

        await Assert.That(plan).IsEqualTo(new WorkshopInstallRejected(Missing));
    }
}