using QMM.App.Library.Models;

namespace QMM.Tests.Unit.Library.WhenStagingLoadOrder;

/// <summary>
/// Drag and drop in the Active list (spec "Load order"): the drop indicator shows where the view model's move puts the
/// row, after the target when dragged down and before it when dragged up.
/// </summary>
public class ForDropPlacement : LibraryViewModelTestBase
{
    // Order: DoubleBackpackSize, Crynano_ModConfigMenu (two folders), blvcknwh1te_QM_MCM_IngameMenu; ShowHunger disabled.
    private const string Backpack = "3348894966 Double Backpack Size";
    private const string Mcm = "3469678797 Mod Configuration Menu";
    private const string IngameMenu = "blvcknwh1te_QM_MCM_IngameMenu";

    [Test]
    public async Task DraggingDown_LandsAfterTheTarget()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Assert.That(Row(library, Backpack).DropPlacementOn(Row(library, IngameMenu))).IsEqualTo(DropPlacement.After);
    }

    [Test]
    public async Task DraggingUp_LandsBeforeTheTarget()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Assert.That(Row(library, IngameMenu).DropPlacementOn(Row(library, Mcm))).IsEqualTo(DropPlacement.Before);
    }

    [Test]
    public async Task OnItself_OrOnAnInactiveRow_LandsNowhere()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Assert.That(Row(library, Backpack).DropPlacementOn(Row(library, Backpack))).IsEqualTo(DropPlacement.None);
        await Assert.That(Row(library, Backpack).DropPlacementOn(Row(library, "ShowHunger"))).IsEqualTo(DropPlacement.None);
        await Assert.That(Row(library, "ShowHunger").DropPlacementOn(Row(library, Backpack))).IsEqualTo(DropPlacement.None);
    }

    // Pairs where the other Crynano_ModConfigMenu folder doesn't sit between the two rows after the move.
    [Test]
    [Arguments(Backpack, IngameMenu)]
    [Arguments(IngameMenu, Backpack)]
    [Arguments(IngameMenu, Mcm)]
    [Arguments(Mcm, IngameMenu)]
    public async Task TheMove_PutsTheRowWhereThePlacementSays(string dragged, string target)
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var placement = Row(library, dragged).DropPlacementOn(Row(library, target));

        library.Move(Row(library, dragged), Row(library, target));

        var folders = library.Active.Rows.Select(row => row.Folder).ToList();
        var expected = placement == DropPlacement.After ? folders.IndexOf(target) + 1 : folders.IndexOf(target) - 1;
        await Assert.That(placement).IsNotEqualTo(DropPlacement.None);
        await Assert.That(folders.IndexOf(dragged)).IsEqualTo(expected);
    }
}