using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;

namespace QMM.Tests.Unit.ModLists.WhenComposingModList;

/// <summary>
/// Spec "Mod lists": Apply to game writes the current list from the Active list, keeping the list's missing mods at
/// their places.
/// </summary>
public class ForMissingModsOfTheStoredList
{
    private readonly ModListComposer _composer = new();

    private static ModList List(params string[] names) => new("Shared", [.. names.Select(name => new ModListEntry(name))]);

    private static string Names(ModList list) => string.Join(",", list.Mods.Select(entry => entry.UniqueModName));

    [Test]
    public async Task AMissingMod_StaysAfterTheEntryItFollowed()
    {
        var merged = _composer.KeepMissing(List("A", "B"), List("A", "X", "B"), ["X"]);

        await Assert.That(Names(merged)).IsEqualTo("A,X,B");
    }

    [Test]
    public async Task AReorderedList_KeepsItsOrder_AroundTheMissingMods()
    {
        var merged = _composer.KeepMissing(List("B", "A", "C"), List("X", "A", "Y", "B", "C", "Z"), ["X", "Y", "Z"]);

        await Assert.That(Names(merged)).IsEqualTo("X,B,A,Y,C,Z");
    }

    [Test]
    public async Task AnEntryNotNamedMissing_IsDropped()
    {
        var merged = _composer.KeepMissing(List("A"), List("A", "Removed", "X"), ["X"]);

        await Assert.That(Names(merged)).IsEqualTo("A,X");
    }

    [Test]
    public async Task NewEntries_AndAMissingModAlreadyListed_AreKeptOnce()
    {
        var merged = _composer.KeepMissing(List("A", "X", "New"), List("X", "A"), ["X"]);

        await Assert.That(Names(merged)).IsEqualTo("A,X,New");
    }

    [Test]
    public async Task TheListKeepsItsName_AndTheMissingEntryItsSource()
    {
        var previous = new ModList("Old", [new ModListEntry("X", "Gone mod", WorkshopId: 123)]);

        var merged = _composer.KeepMissing(new ModList("Shared", []), previous, ["X"]);

        await Assert.That(merged.Name).IsEqualTo("Shared");
        await Assert.That(merged.Mods.Single()).IsEqualTo(new ModListEntry("X", "Gone mod", WorkshopId: 123));
    }
}