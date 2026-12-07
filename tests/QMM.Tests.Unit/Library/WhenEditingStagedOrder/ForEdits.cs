using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Library.WhenEditingStagedOrder;

/// <summary>
/// The intention-named edits change only the staged load order; <c>modprefs.json</c> waits for Save.
/// </summary>
public class ForEdits : StagedOrderEditorTestBase
{
    public ForEdits()
    {
        Load(new ModLoadOrder(["A", "B", "C", "D"], ["D"]), "A", "B", "C", "D");
    }

    [Test]
    public async Task Activate_PutsTheModsAtTheEnd()
    {
        Editor.Activate(["D"]);

        await Assert.That(ActiveNames()).IsEqualTo("A,B,C,D");
        await Assert.That(Staged.ChangeCount).IsEqualTo(1);
        await Assert.That(ModPrefs.WriteCount).IsEqualTo(0);
    }

    [Test]
    public async Task Deactivate_TakesTheModsOut()
    {
        Editor.Deactivate(["A", "C"]);

        await Assert.That(ActiveNames()).IsEqualTo("B");
    }

    [Test]
    public async Task MoveTo_PutsTheModAtTheTargetsPlace()
    {
        Editor.MoveTo("C", "A");

        await Assert.That(ActiveNames()).IsEqualTo("C,A,B");
    }

    [Test]
    public async Task MoveBy_MovesByTheOffset()
    {
        Editor.MoveBy("A", 1);

        await Assert.That(ActiveNames()).IsEqualTo("B,A,C");
    }

    [Test]
    public async Task StageActiveOrder_StagesExactlyThatList()
    {
        Editor.StageActiveOrder(["D", "A"]);

        await Assert.That(ActiveNames()).IsEqualTo("D,A");
    }

    [Test]
    public async Task NothingIsStaged_WhileTheLoadOrderIsUnknown()
    {
        Staged.Reset(null, ["A", "B"], App.Library.Models.StagedEdits.Discard);

        Editor.Activate(["A"]);
        Editor.StageActiveOrder(["B"]);

        await Assert.That(Staged.Staged).IsNull();
        await Assert.That(Staged.HasChanges).IsFalse();
    }
}