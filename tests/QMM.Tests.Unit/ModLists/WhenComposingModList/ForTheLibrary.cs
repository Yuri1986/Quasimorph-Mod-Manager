using QMM.Core.Library.Models;
using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.ModLists.WhenComposingModList;

/// <summary>
/// Spec "Mod lists": a list keeps the Active list in load order with each mod's title and download source.
/// </summary>
public class ForTheLibrary
{
    private readonly LibraryFixture _fixture = new();
    private readonly ModListComposer _composer = new();

    private IReadOnlyList<InstalledMod> Mods() => _fixture.ExistingInstall().Mods;

    [Test]
    public async Task EachEntryCarriesItsSource_InTheGivenOrder()
    {
        var list = _composer.Compose(
            "  Testing  ",
            ["blvcknwh1te_QM_MCM_IngameMenu", "DoubleBackpackSize", "Crynano_ModConfigMenu", "DoubleBackpackSize"],
            Mods());

        await Assert.That(list.Name).IsEqualTo("Testing");
        await Assert.That(list.Mods).IsEquivalentTo(
            [
                new ModListEntry("blvcknwh1te_QM_MCM_IngameMenu", "blvcknwh1te_QM_MCM_IngameMenu"),
                new ModListEntry("DoubleBackpackSize", "3348894966 Double Backpack Size", WorkshopId: 3348894966),
                new ModListEntry("Crynano_ModConfigMenu", "3469678797 Mod Configuration Menu", WorkshopId: 3469678797),
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task AGitHubMod_KeepsItsRepository()
    {
        var mod = _fixture.Mod("QM_SortToTabs", "SortToTabs", new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "*.zip", "v1", null, IncludePrerelease: false));

        var entry = _composer.Compose("A", ["SortToTabs"], [mod]).Mods.Single();

        await Assert.That(entry.GitHubRepository).IsEqualTo("NBKRedSpy/QM_SortToTabs");
        await Assert.That(entry.CanDownload).IsTrue();
    }

    [Test]
    public async Task Missing_ListsTheEntriesNoFolderProvides()
    {
        var list = new ModList("A", [new("DoubleBackpackSize"), new("Gone", "Gone mod", WorkshopId: 1), new("ShowHunger")]);

        var missing = _composer.Missing(list, Mods());

        await Assert.That(missing.Select(entry => entry.UniqueModName)).IsEquivalentTo(["Gone"]);
    }

    [Test]
    [Arguments("Minimal", "Minimal (3)")]
    [Arguments(" minimal ", "minimal (3)")]
    [Arguments("New", "New")]
    public async Task UniqueName_AppendsANumberToATakenName(string name, string expected)
    {
        IReadOnlyList<ModList> existing = [new("Minimal", []), new("Minimal (2)", [])];

        await Assert.That(_composer.UniqueName(name, existing)).IsEqualTo(expected);
    }
}