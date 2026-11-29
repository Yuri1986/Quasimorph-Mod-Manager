using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Services;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.LoadOrder.WhenAutoSorting;

/// <summary>
/// Spec "Auto-sort": every mod after all of its dependencies, otherwise the current order; acceptance test 9.
/// </summary>
public class ForDependencies
{
    private readonly LibraryFixture _fixture = new();
    private readonly LoadOrderSorter _sorter = new();

    private string Sort(string order, params InstalledMod[] mods)
    {
        var result = _sorter.Sort(order.Length == 0 ? [] : order.Split(','), mods);
        return string.Join(",", result.Order);
    }

    [Test]
    public async Task ModConfigMenu_MovesBeforeTheIngameMenu()
    {
        var snapshot = _fixture.ObservedMcmOrder();

        var result = _sorter.Sort(snapshot.LoadOrder!.Order, snapshot.Mods);

        await Assert.That(result.HasCycles).IsFalse();
        await Assert.That(string.Join(",", result.Order))
            .IsEqualTo("DoubleBackpackSize,Crynano_ModConfigMenu,blvcknwh1te_QM_MCM_IngameMenu,ShowHunger");
    }

    [Test]
    public async Task AnOrderThatFits_IsUnchanged()
    {
        await Assert.That(Sort("C,B,A", _fixture.Mod("a", "A", dependencies: ["B"]), _fixture.Mod("b", "B", dependencies: ["C"]), _fixture.Mod("c", "C")))
            .IsEqualTo("C,B,A");
    }

    [Test]
    public async Task OnlyWhatADependencyForces_Moves()
    {
        // A needs D: A moves after D; B and C keep their order relative to everything else.
        await Assert.That(Sort("A,B,C,D", _fixture.Mod("a", "A", dependencies: ["D"]), _fixture.Mod("b", "B"), _fixture.Mod("c", "C"), _fixture.Mod("d", "D")))
            .IsEqualTo("B,C,D,A");
    }

    [Test]
    public async Task AChainIsSorted()
    {
        await Assert.That(Sort("A,B,C", _fixture.Mod("a", "A", dependencies: ["B"]), _fixture.Mod("b", "B", dependencies: ["C"]), _fixture.Mod("c", "C")))
            .IsEqualTo("C,B,A");
    }

    [Test]
    public async Task EntriesForMissingMods_StayInPlace()
    {
        await Assert.That(Sort("Gone,A,B", _fixture.Mod("a", "A", dependencies: ["B"]), _fixture.Mod("b", "B")))
            .IsEqualTo("Gone,B,A");
    }

    [Test]
    public async Task InstalledModsMissingFromOrder_AreAppendedAndSorted()
    {
        await Assert.That(Sort("A", _fixture.Mod("a", "A", dependencies: ["New"]), _fixture.Mod("new", "New")))
            .IsEqualTo("New,A");
    }

    [Test]
    public async Task DependenciesThatArentInstalled_AreIgnored()
    {
        await Assert.That(Sort("A,B", _fixture.Mod("a", "A", dependencies: ["Missing"]), _fixture.Mod("b", "B")))
            .IsEqualTo("A,B");
    }

    [Test]
    public async Task DuplicateCopies_ContributeAllTheirDependencies()
    {
        await Assert.That(Sort("A,B,C", _fixture.Mod("a1", "A", dependencies: ["B"]), _fixture.Mod("a2", "A", dependencies: ["C"]), _fixture.Mod("b", "B"), _fixture.Mod("c", "C")))
            .IsEqualTo("B,C,A");
    }

    [Test]
    public async Task RepeatedEntries_AreKeptOnce()
    {
        await Assert.That(Sort("A,B,A", _fixture.Mod("a", "A"), _fixture.Mod("b", "B"))).IsEqualTo("A,B");
    }

    [Test]
    public async Task FoldersWithoutManifest_AreIgnored()
    {
        await Assert.That(Sort("A", _fixture.Mod("a", "A"), _fixture.WithoutManifest("Broken"))).IsEqualTo("A");
    }
}