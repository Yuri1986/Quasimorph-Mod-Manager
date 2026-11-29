using QMM.Core.LoadOrder.Services;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.LoadOrder.WhenAutoSorting;

/// <summary>
/// Spec "Auto-sort": cycles are reported, not guessed.
/// </summary>
public class ForCycles
{
    private readonly LibraryFixture _fixture = new();
    private readonly LoadOrderSorter _sorter = new();

    [Test]
    public async Task ATwoModCycle_IsReported_AndTheOrderIsUnchanged()
    {
        string[] order = ["X", "B", "A"];

        var result = _sorter.Sort(order, [_fixture.Mod("a", "A", dependencies: ["B"]), _fixture.Mod("b", "B", dependencies: ["A"]), _fixture.Mod("x", "X")]);

        await Assert.That(result.HasCycles).IsTrue();
        await Assert.That(result.Order).IsSameReferenceAs(order);
        await Assert.That(result.Cycles.Single().ToString()).IsEqualTo("B → A → B");
    }

    [Test]
    public async Task ALongerCycle_IsReportedAsAPath()
    {
        var result = _sorter.Sort(
            ["A", "B", "C", "D"],
            [
                _fixture.Mod("a", "A", dependencies: ["B"]),
                _fixture.Mod("b", "B", dependencies: ["C"]),
                _fixture.Mod("c", "C", dependencies: ["A"]),
                _fixture.Mod("d", "D", dependencies: ["A"]),
            ]);

        // D only depends on the cycle; it isn't part of it.
        await Assert.That(result.Cycles.Single().ToString()).IsEqualTo("A → B → C → A");
    }

    [Test]
    public async Task AModThatNeedsItself_IsACycleOfOne()
    {
        var result = _sorter.Sort(["A", "B"], [_fixture.Mod("a", "A", dependencies: ["A"]), _fixture.Mod("b", "B")]);

        await Assert.That(result.Cycles.Single().ToString()).IsEqualTo("A → A");
    }

    [Test]
    public async Task SeparateCycles_AreEachReported()
    {
        var result = _sorter.Sort(
            ["A", "B", "C", "D"],
            [
                _fixture.Mod("a", "A", dependencies: ["B"]),
                _fixture.Mod("b", "B", dependencies: ["A"]),
                _fixture.Mod("c", "C", dependencies: ["D"]),
                _fixture.Mod("d", "D", dependencies: ["C"]),
            ]);

        await Assert.That(result.Cycles.Select(cycle => cycle.ToString())).IsEquivalentTo(["A → B → A", "C → D → C"]);
    }
}