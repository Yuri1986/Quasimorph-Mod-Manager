using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Models;
using QMM.Core.LoadOrder.Services;

namespace QMM.Tests.Unit.LoadOrder.WhenEditingLoadOrder;

public class ForMove
{
    private readonly LoadOrderEditor _editor = new();

    private string Move(string order, string name, string anchor, LoadOrderPlacement placement) =>
        string.Join(",", _editor.Move(new ModLoadOrder(order.Split(','), []), name, anchor, placement).Order);

    [Test]
    [Arguments("A,B,C,D", "A", "C", LoadOrderPlacement.After, "B,C,A,D")]
    [Arguments("A,B,C,D", "D", "B", LoadOrderPlacement.Before, "A,D,B,C")]
    [Arguments("A,B,C,D", "B", "A", LoadOrderPlacement.Before, "B,A,C,D")]
    [Arguments("A,B,C,D", "C", "D", LoadOrderPlacement.After, "A,B,D,C")]
    public async Task TheNameLandsNextToTheAnchor(string order, string name, string anchor, LoadOrderPlacement placement, string expected)
    {
        await Assert.That(Move(order, name, anchor, placement)).IsEqualTo(expected);
    }

    [Test]
    public async Task EntriesForMissingMods_KeepTheirPlace()
    {
        // "Gone" is in Order but not installed: only the moved name changes place.
        await Assert.That(Move("A,Gone,B,C", "C", "A", LoadOrderPlacement.After)).IsEqualTo("A,C,Gone,B");
    }

    [Test]
    public async Task ANameMissingFromOrder_IsInserted()
    {
        await Assert.That(Move("A,B", "New", "A", LoadOrderPlacement.After)).IsEqualTo("A,New,B");
    }

    [Test]
    public async Task AnAnchorMissingFromOrder_SendsTheNameToTheEnd()
    {
        await Assert.That(Move("A,B,C", "A", "NotListed", LoadOrderPlacement.Before)).IsEqualTo("B,C,A");
    }

    [Test]
    public async Task OntoItself_ChangesNothing()
    {
        var loadOrder = new ModLoadOrder(["A", "B"], ["A"]);

        await Assert.That(_editor.Move(loadOrder, "A", "A", LoadOrderPlacement.After)).IsSameReferenceAs(loadOrder);
    }

    [Test]
    public async Task Disabled_IsKept()
    {
        var result = _editor.Move(new ModLoadOrder(["A", "B"], ["A"]), "A", "B", LoadOrderPlacement.After);

        await Assert.That(string.Join(",", result.Disabled)).IsEqualTo("A");
    }
}