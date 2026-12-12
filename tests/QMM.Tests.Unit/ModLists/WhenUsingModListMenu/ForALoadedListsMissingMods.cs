using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.ModLists.Services;
using QMM.Core.Library.Models;
using QMM.Core.ModLists.Models;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.ModLists.WhenUsingModListMenu;

/// <summary>
/// Spec "Mod lists": a loaded list keeps the mods that aren't installed, also through later applies, so a missing mod
/// that installs later still joins the Active list; such a mod is no change to apply, even when it was removed earlier in
/// this run.
/// </summary>
public class ForALoadedListsMissingMods : ModListMenuTestBase
{
    [Test]
    public async Task AnUnrelatedApply_KeepsTheMissingMod_AtItsPlace()
    {
        var menu = await Menu(List("Default", SavedActive), List("Shared", "ShowHunger", "Gone", "DoubleBackpackSize"));
        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        Row(Library, "ShowHunger").MoveDownCommand.Execute(null);
        await Library.SaveCommand.ExecuteAsync(null);

        await Assert.That(StoredNames("Shared")).IsEquivalentTo(["DoubleBackpackSize", "ShowHunger", "Gone"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task AMissingModInstalledAfterAnUnrelatedApply_JoinsTheActiveList()
    {
        var menu = await Menu(List("Default", SavedActive), List("Shared", "ShowHunger", "Gone", "DoubleBackpackSize"));
        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);
        Row(Library, "ShowHunger").MoveDownCommand.Execute(null);
        await Library.SaveCommand.ExecuteAsync(null);

        await Rescan([.. Fixture.ExistingInstall().Mods, Fixture.Mod("Gone", "Gone")]);

        await Assert.That(Library.ActiveNames).Contains("Gone");
        await Assert.That(Library.HasChanges).IsTrue();
    }

    [Test]
    public async Task AModRemovedBeforeTheLoad_IsMissing_NotAChange()
    {
        var menu = await Menu(List("Default", SavedActive), List("Hunger", "ShowHunger", "DoubleBackpackSize"));
        await Rescan([.. Fixture.ExistingInstall().Mods.Where(mod => mod.Folder != "ShowHunger")]);

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Assert.That(Library.ChangeCount).IsEqualTo(0);
        await Assert.That(StoredNames("Hunger")).IsEquivalentTo(["ShowHunger", "DoubleBackpackSize"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task AModOfTheListRemovedAfterTheLoad_IsAChange_AndLeavesTheListOnApply()
    {
        var menu = await Menu(List("Default", SavedActive), List("Hunger", "ShowHunger", "DoubleBackpackSize"));
        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);

        await Rescan([.. Fixture.ExistingInstall().Mods.Where(mod => mod.Folder != "ShowHunger")]);
        await Assert.That(Library.ChangeCount).IsEqualTo(1);
        await Library.SaveCommand.ExecuteAsync(null);

        await Assert.That(StoredNames("Hunger")).IsEquivalentTo(["DoubleBackpackSize"]);
        await Assert.That(Library.HasChanges).IsFalse();
    }

    // A scan that finds mods and the load order in modprefs.json, where the installer added a new mod disabled.
    private async Task Rescan(IReadOnlyList<InstalledMod> mods)
    {
        var saved = Builder.ModPrefs.Current!;
        var added = mods.Select(mod => mod.UniqueModName!).Where(name => !saved.Order.Contains(name)).ToList();
        Builder.UseLibrary(LibraryFixture.Snapshot(mods, new ModLoadOrder([.. saved.Order, .. added], [.. saved.Disabled, .. added])));
        await Library.RefreshCommand.ExecuteAsync(null);
    }
}