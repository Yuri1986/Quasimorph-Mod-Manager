using QMM.App.Dialogs.Models;
using QMM.App.Operations.Models;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.Library.WhenStagingLoadOrder;

/// <summary>
/// Spec "Enable, disable and load order": » and « (and a double-click) move mods between the Inactive and the Active
/// list as staged changes; nothing is written until Save.
/// </summary>
public class ForActivateAndDeactivate : LibraryViewModelTestBase
{
    private const string Backpack = "3348894966 Double Backpack Size";

    [Test]
    public async Task Deactivating_MovesTheModToInactive_WithoutWriting()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var backpack = Row(library, Backpack);

        await backpack.ToggleActiveCommand.ExecuteAsync(null);

        await Assert.That(backpack.IsActive).IsFalse();
        await Assert.That(backpack.Status).IsEqualTo(ModStatus.UnknownBaseline);
        await Assert.That(library.Inactive.Rows).Contains(backpack);
        await Assert.That(library.Inactive.SelectedRows).Contains(backpack);
        await Assert.That(library.SelectedMod).IsSameReferenceAs(backpack);
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(library.SaveText).IsEqualTo("Apply to game (1)");
    }

    [Test]
    public async Task Activating_AppendsTheModToTheEndOfTheLoadOrder()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.Inactive.SelectedRows.Add(Row(library, "ShowHunger"));

        await library.ActivateCommand.ExecuteAsync(null);

        await Assert.That(library.Active.Rows[^1].Folder).IsEqualTo("ShowHunger");
        await Assert.That(Row(library, "ShowHunger").LoadPosition).IsEqualTo(4);
        await Assert.That(library.Inactive.Rows).IsEmpty();
        await Assert.That(library.HasChanges).IsTrue();
    }

    [Test]
    public async Task SeveralSelectedMods_MoveTogether()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.Active.SelectedRows.Add(Row(library, Backpack));
        library.Active.SelectedRows.Add(Row(library, "blvcknwh1te_QM_MCM_IngameMenu"));

        await library.DeactivateCommand.ExecuteAsync(null);

        await Assert.That(library.Inactive.Rows.Select(row => row.Folder))
            .IsEquivalentTo([Backpack, "blvcknwh1te_QM_MCM_IngameMenu", "ShowHunger"]);
        await Assert.That(library.ChangeCount).IsEqualTo(2);
    }

    [Test]
    public async Task DeactivatingADependency_WarnsOnTheDependentMod()
    {
        var library = await RefreshedLibrary(Fixture.ObservedMcmOrder() with { Problems = [] });

        await Row(library, "3469678797 Mod Configuration Menu").ToggleActiveCommand.ExecuteAsync(null);

        await Assert.That(Row(library, "blvcknwh1te_QM_MCM_IngameMenu").HasWarning).IsTrue();
    }

    [Test]
    public async Task TogglingBack_LeavesNothingToSave()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var hunger = Row(library, "ShowHunger");

        await hunger.ToggleActiveCommand.ExecuteAsync(null);
        await hunger.ToggleActiveCommand.ExecuteAsync(null);

        await Assert.That(library.HasChanges).IsFalse();
        await Assert.That(library.SaveText).IsEqualTo("Applied");
    }

    [Test]
    public async Task WithAnUnknownLoadOrder_ItScansAgainInsteadOfGuessing()
    {
        var library = await RefreshedLibrary(Common.Library.Services.LibraryFixture.Snapshot([Fixture.Mod("ShowHunger", "ShowHunger")]));

        await Row(library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);

        await Assert.That(Builder.Guard.Requests[^1]).IsEqualTo(Operation.EnableDisable);
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(2);
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
    }

    [Test]
    public async Task WithAnUnknownLoadOrder_ARefusedGuardChangesNothing()
    {
        var library = await RefreshedLibrary(Common.Library.Services.LibraryFixture.Snapshot([Fixture.Mod("ShowHunger", "ShowHunger")]));
        Builder.Guard.Decision = GuardDecision.Refused;

        await Row(library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);

        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(1);
        await Assert.That(library.HasChanges).IsFalse();
        await Assert.That(Builder.Dialogs.Shown.Where(dialog => dialog.Kind == DialogKind.Error)).IsEmpty();
    }

    [Test]
    public async Task AFolderWithoutManifest_HasNothingToToggle()
    {
        var library = await RefreshedLibrary(LibrarySnapshot.Empty with
        {
            Mods = [Fixture.WithoutManifest("Broken")],
            LoadOrder = new ModLoadOrder([], []),
        });

        await Row(library, "Broken").ToggleActiveCommand.ExecuteAsync(null);

        await Assert.That(Builder.Guard.Requests).IsEquivalentTo([Operation.Scan]);
        await Assert.That(library.HasChanges).IsFalse();
    }
}