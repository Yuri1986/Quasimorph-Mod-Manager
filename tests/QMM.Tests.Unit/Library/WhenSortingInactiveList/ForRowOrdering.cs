using QMM.App.Library.Services;
using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Library.WhenSortingInactiveList;

/// <summary>
/// Issue #177: the Inactive list's orders. Mods that can be activated come first; mods without a value for the key
/// come last in either direction; ties go by name.
/// </summary>
public class ForRowOrdering : InactiveSortTestBase
{
    private static readonly Dictionary<string, string> Authors = new(StringComparer.Ordinal)
    {
        ["100 Zulu"] = "carol",
        ["200 Mike"] = "Alice",
        ["Bravo"] = "owner",
    };

    [Test]
    [Arguments(ModSortKey.Name, SortDirection.Ascending, "Bravo,Hand made,200 Mike,100 Zulu,Aardvark broken")]
    [Arguments(ModSortKey.Name, SortDirection.Descending, "100 Zulu,200 Mike,Hand made,Bravo,Aardvark broken")]
    [Arguments(ModSortKey.Author, SortDirection.Ascending, "200 Mike,100 Zulu,Bravo,Hand made,Aardvark broken")]
    [Arguments(ModSortKey.Author, SortDirection.Descending, "Bravo,100 Zulu,200 Mike,Hand made,Aardvark broken")]
    [Arguments(ModSortKey.Installed, SortDirection.Descending, "200 Mike,Bravo,100 Zulu,Hand made,Aardvark broken")]
    [Arguments(ModSortKey.Installed, SortDirection.Ascending, "100 Zulu,Bravo,200 Mike,Hand made,Aardvark broken")]
    [Arguments(ModSortKey.Updated, SortDirection.Descending, "100 Zulu,200 Mike,Bravo,Hand made,Aardvark broken")]
    [Arguments(ModSortKey.Updated, SortDirection.Ascending, "Bravo,200 Mike,100 Zulu,Hand made,Aardvark broken")]
    public async Task EachOrder_PutsTheRowsWhereItSays(ModSortKey key, SortDirection direction, string expected)
    {
        var library = await InactiveLibrary();

        var sorted = new ModRowOrdering().Sort(library.Inactive.Rows, new ModSortOrder(key, direction), Authors);

        await Assert.That(string.Join(",", sorted.Select(row => row.Folder))).IsEqualTo(expected);
    }

    [Test]
    [Arguments(ModSortKey.Author, SortDirection.Ascending)]
    [Arguments(ModSortKey.Author, SortDirection.Descending)]
    [Arguments(ModSortKey.Installed, SortDirection.Ascending)]
    [Arguments(ModSortKey.Installed, SortDirection.Descending)]
    [Arguments(ModSortKey.Updated, SortDirection.Ascending)]
    [Arguments(ModSortKey.Updated, SortDirection.Descending)]
    public async Task Ties_GoByName_AToZ_InEitherDirection(ModSortKey key, SortDirection direction)
    {
        var installedAt = Day.AddDays(1);
        var uploadedAt = Day.AddDays(-1);
        var mods = new[]
        {
            Fixture.Mod("300 Yak", "Yak", new WorkshopModSource(300), state: new ModStateEntry("300 Yak", "Yak", "Yak", new WorkshopModSource(300), uploadedAt, installedAt)),
            Fixture.Mod("400 Alpha", "Alpha", new WorkshopModSource(400), state: new ModStateEntry("400 Alpha", "Alpha", "Alpha", new WorkshopModSource(400), uploadedAt, installedAt)),
        };
        var library = await RefreshedLibrary(Common.Library.Services.LibraryFixture.Snapshot(mods, new ModLoadOrder([], ["Yak", "Alpha"])));
        var authors = new Dictionary<string, string>(StringComparer.Ordinal) { ["300 Yak"] = "carol", ["400 Alpha"] = "carol" };

        var sorted = new ModRowOrdering().Sort(library.Inactive.Rows, new ModSortOrder(key, direction), authors);

        await Assert.That(string.Join(",", sorted.Select(row => row.Folder))).IsEqualTo("400 Alpha,300 Yak");
    }

    [Test]
    public async Task NamesIgnoreCase()
    {
        var library = await InactiveLibrary();
        var authors = new Dictionary<string, string>(StringComparer.Ordinal) { ["100 Zulu"] = "alice", ["200 Mike"] = "Bob" };

        var sorted = new ModRowOrdering().Sort(library.Inactive.Rows, new ModSortOrder(ModSortKey.Author, SortDirection.Ascending), authors);

        await Assert.That(sorted[0].Folder).IsEqualTo("100 Zulu");
        await Assert.That(sorted[1].Folder).IsEqualTo("200 Mike");
    }
}