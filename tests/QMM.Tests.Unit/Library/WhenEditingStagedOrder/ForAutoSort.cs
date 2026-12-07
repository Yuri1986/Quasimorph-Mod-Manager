using QMM.App.Dialogs.Models;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.Library.WhenEditingStagedOrder;

/// <summary>
/// Auto-sort stages an order that puts every active mod after its dependencies; it reports a cycle and an order that
/// is already sorted.
/// </summary>
public class ForAutoSort : StagedOrderEditorTestBase
{
    private readonly LibraryFixture _fixture = new();

    [Test]
    public async Task PutsADependentAfterItsDependency_AsAStagedChange()
    {
        IReadOnlyList<InstalledMod> mods = [_fixture.Mod("Menu", "Menu", dependencies: ["Mcm"]), _fixture.Mod("Mcm", "Mcm")];
        Load(new ModLoadOrder(["Menu", "Mcm"], []), "Menu", "Mcm");

        await Editor.AutoSortAsync(mods);

        await Assert.That(ActiveNames()).IsEqualTo("Mcm,Menu");
        await Assert.That(Staged.HasChanges).IsTrue();
        await Assert.That(ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(Dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task ASortedOrder_IsLeftAlone_AndSaysSo()
    {
        IReadOnlyList<InstalledMod> mods = [_fixture.Mod("Mcm", "Mcm"), _fixture.Mod("Menu", "Menu", dependencies: ["Mcm"])];
        Load(new ModLoadOrder(["Mcm", "Menu"], []), "Mcm", "Menu");

        await Editor.AutoSortAsync(mods);

        await Assert.That(Staged.HasChanges).IsFalse();
        var dialog = Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(dialog.Title).IsEqualTo("Auto-sort");
    }

    [Test]
    public async Task ACycle_IsReported_AndNothingChanges()
    {
        IReadOnlyList<InstalledMod> mods = [_fixture.Mod("A", "A", dependencies: ["B"]), _fixture.Mod("B", "B", dependencies: ["A"])];
        Load(new ModLoadOrder(["A", "B"], []), "A", "B");

        await Editor.AutoSortAsync(mods);

        var dialog = Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Message).Contains("A → B → A");
        await Assert.That(ActiveNames()).IsEqualTo("A,B");
        await Assert.That(Staged.HasChanges).IsFalse();
    }

    [Test]
    public async Task DoesNothing_WhileTheLoadOrderIsUnknown()
    {
        Staged.Reset(null, ["A"], App.Library.Models.StagedEdits.Discard);

        await Editor.AutoSortAsync([_fixture.Mod("A", "A")]);

        await Assert.That(Dialogs.Shown).IsEmpty();
        await Assert.That(Staged.Staged).IsNull();
    }
}