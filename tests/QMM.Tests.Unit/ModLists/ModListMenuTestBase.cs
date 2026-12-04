using QMM.App.Library.ViewModels;
using QMM.App.ModLists.ViewModels;
using QMM.Core.ModLists.Models;
using QMM.Tests.Unit.Library;

namespace QMM.Tests.Unit.ModLists;

/// <summary>
/// The Mod list ▾ menu over a refreshed library with the existing install (active: DoubleBackpackSize,
/// Crynano_ModConfigMenu, blvcknwh1te_QM_MCM_IngameMenu; inactive: ShowHunger).
/// </summary>
public abstract class ModListMenuTestBase : LibraryViewModelTestBase
{
    protected static readonly string[] SavedActive = ["DoubleBackpackSize", "Crynano_ModConfigMenu", "blvcknwh1te_QM_MCM_IngameMenu"];

    protected LibraryViewModel Library { get; private set; } = null!;

    protected async Task<ModListMenuViewModel> Menu(params ModList[] lists)
    {
        Builder.ModLists.Document = new ModListsDocument(lists.FirstOrDefault()?.Name, lists);
        Library = await RefreshedLibrary(Fixture.ExistingInstall());
        var menu = Builder.BuildModLists(Library);
        await menu.LoadAsync();
        return menu;
    }

    protected static ModList List(string name, params string[] names) =>
        new(name, [.. names.Select(uniqueName => new ModListEntry(uniqueName))]);

    protected IReadOnlyList<string> StoredNames(string list) =>
        [.. Builder.ModLists.Document.Lists.Single(item => item.Name == list).Mods.Select(entry => entry.UniqueModName)];
}