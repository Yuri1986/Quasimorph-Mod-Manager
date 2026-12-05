using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Services;

namespace QMM.Tests.Unit.LoadOrder.WhenStagingEdits;

/// <summary>
/// The pure edits behind the Inactive and Active lists (spec "Enable, disable and load order").
/// </summary>
public class ForLoadOrderStaging
{
    private static readonly string[] Installed = ["A", "B", "C", "D"];

    private readonly LoadOrderStaging _staging = new();

    private static ModLoadOrder Order(string[] order, params string[] disabled) => new(order, disabled);

    [Test]
    public async Task ActiveNames_FollowTheOrder_ThenInstalledModsMissingFromIt()
    {
        var active = _staging.ActiveNames(Order(["C", "X", "A", "B"], "B"), Installed);

        await Assert.That(active).IsEquivalentTo(["C", "A", "D"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task Activate_AppendsToTheEndAndClearsDisabled()
    {
        var result = _staging.Activate(Order(["A", "B", "C", "D"], "B"), Installed, ["B"]);

        await Assert.That(result.Disabled).IsEmpty();
        await Assert.That(string.Join(",", result.Order)).IsEqualTo("A,C,D,B");
    }

    [Test]
    public async Task Deactivate_AddsToDisabledOnce_AndKeepsTheOrder()
    {
        var result = _staging.Deactivate(Order(["A", "B", "C"], "B"), ["B", "C"]);

        await Assert.That(string.Join(",", result.Disabled)).IsEqualTo("B,C");
        await Assert.That(string.Join(",", result.Order)).IsEqualTo("A,B,C");
    }

    [Test]
    public async Task Move_StaysInsideTheActiveList_AndKeepsOtherEntriesAfterIt()
    {
        var start = Order(["A", "X", "B", "C", "D"], "C");

        var up = _staging.Move(start, Installed, "D", -1);
        var top = _staging.Move(start, Installed, "A", -1);

        await Assert.That(string.Join(",", up.Order)).IsEqualTo("A,D,B,X,C");
        await Assert.That(top).IsSameReferenceAs(start);
    }

    [Test]
    public async Task MoveTo_TakesTheTargetsPlace()
    {
        var result = _staging.MoveTo(Order(["A", "B", "C", "D"]), Installed, "D", "B");

        await Assert.That(string.Join(",", result.Order)).IsEqualTo("A,D,B,C");
    }

    [Test]
    public async Task Reorder_KeepsActiveModsTheSortLeftOut_AtTheEnd()
    {
        var result = _staging.Reorder(Order(["A", "B", "C", "D"]), Installed, ["C", "A", "Z"]);

        await Assert.That(string.Join(",", result.Order)).IsEqualTo("C,A,B,D");
    }

    [Test]
    public async Task ApplyActive_MakesExactlyTheListedInstalledModsActive()
    {
        var result = _staging.ApplyActive(Order(["A", "B", "X"], "C"), Installed, ["C", "Gone", "A", "C"]);

        await Assert.That(_staging.ActiveNames(result, Installed)).IsEquivalentTo(["C", "A"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(string.Join(",", result.Disabled)).IsEqualTo("B,D");
        await Assert.That(string.Join(",", result.Order)).IsEqualTo("C,A,B,X");
    }

    [Test]
    public async Task Normalize_PutsActiveModsFirst()
    {
        var result = _staging.Normalize(Order(["A", "B", "C"], "A"), Installed);

        await Assert.That(string.Join(",", result.Order)).IsEqualTo("B,C,D,A");
    }

    [Test]
    public async Task CountChanges_CountsSwitchedAndMovedMods()
    {
        var saved = Order(["A", "B", "C", "D"]);

        await Assert.That(_staging.CountChanges(saved, saved, Installed)).IsEqualTo(0);
        await Assert.That(_staging.CountChanges(saved, Order(["D", "A", "B", "C"]), Installed)).IsEqualTo(1);
        await Assert.That(_staging.CountChanges(saved, Order(["B", "A", "C", "D"], "D"), Installed)).IsEqualTo(2);
        await Assert.That(_staging.CountChanges(saved, Order(["D", "C", "B", "A"]), Installed)).IsEqualTo(3);
    }
}