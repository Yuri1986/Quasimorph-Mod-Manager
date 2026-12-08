using QMM.App.Library.Models;
using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Library.WhenRescanningWithStagedEdits;

/// <summary>
/// A mod installed while edits are staged joins the staged load order as the installer wrote it: inactive (issue #133).
/// </summary>
public class ForNewlyInstalledMod : StagedOrderEditorTestBase
{
    public ForNewlyInstalledMod()
    {
        Load(new ModLoadOrder(["A", "B"], []), "A", "B");
        Editor.Deactivate(["A"]);
    }

    [Test]
    public async Task TheNewModStaysInactive_AndTheEditsStay()
    {
        Staged.Reset(new ModLoadOrder(["A", "B", "New"], ["New"]), ["A", "B", "New"], StagedEdits.Keep);

        await Assert.That(ActiveNames()).IsEqualTo("B");
        await Assert.That(Staged.OrderChangeCount).IsEqualTo(1);
    }

    [Test]
    public async Task SavingKeepsTheNewModDisabled()
    {
        Staged.Reset(new ModLoadOrder(["A", "B", "New"], ["New"]), ["A", "B", "New"], StagedEdits.Keep);

        await Assert.That(Staged.ToSave()!.Disabled).IsEquivalentTo(["A", "New"]);
    }
}