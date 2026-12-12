using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;

namespace QMM.Tests.Unit.ModLists.WhenComposingModList;

/// <summary>
/// Spec "Mod lists", Missing mods: "Remove from list" takes the named entries out of a list, the others keeping their
/// order.
/// </summary>
public class ForEntriesToRemove
{
    private readonly ModListComposer _composer = new();

    [Test]
    public async Task TheNamedEntries_LeaveTheList_TheOthersKeepTheirOrderAndDetails()
    {
        var c = new ModListEntry("C", "C title", WorkshopId: 3);
        var a = new ModListEntry("A", "A title", GitHubRepository: "o/a");
        var list = new ModList("Shared", [c, new ModListEntry("X"), a, new ModListEntry("Y")]);

        var trimmed = _composer.Without(list, ["X", "Y"]);

        await Assert.That(trimmed.Name).IsEqualTo("Shared");
        await Assert.That(trimmed.Mods).IsEquivalentTo([c, a], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task NamesCompareOrdinally()
    {
        var list = new ModList("Shared", [new ModListEntry("Mod"), new ModListEntry("mod")]);

        var trimmed = _composer.Without(list, ["mod"]);

        await Assert.That(trimmed.Mods.Select(entry => entry.UniqueModName)).IsEquivalentTo(["Mod"]);
    }
}