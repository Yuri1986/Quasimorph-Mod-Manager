using QMM.Core.Library.Models;
using QMM.Tests.Common.AppData.Services;

namespace QMM.Tests.Unit.Library.WhenStoringState;

/// <summary>
/// state.json's folder keys are compared the way the OS compares paths.
/// </summary>
public class ForFolderCase : LibraryTestBase
{
    private static ModStateEntry Entry(string folder) =>
        new(folder, folder, folder, new ManualModSource(), null, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));

    [Test]
    public async Task WhereTheOsComparesPathsExactly_FoldersInAnotherCase_KeepTheirOwnEntries()
    {
        Location = new FixedAppDataLocation(Path.GetTempPath()) { PathComparison = StringComparison.Ordinal };
        using var store = CreateStateStore();

        await store.SetAsync(Entry("Mod"));
        await store.SetAsync(Entry("mod"));
        await store.RemoveAsync("MOD");

        var entries = await store.LoadAsync();
        await Assert.That(entries.Count).IsEqualTo(2);
        await Assert.That(entries["Mod"].UniqueModName).IsEqualTo("Mod");
        await Assert.That(entries["mod"].UniqueModName).IsEqualTo("mod");
    }

    [Test]
    public async Task WhereTheOsIgnoresCase_FoldersInAnotherCase_ShareOneEntry()
    {
        Location = new FixedAppDataLocation(Path.GetTempPath()) { PathComparison = StringComparison.OrdinalIgnoreCase };
        using var store = CreateStateStore();

        await store.SetAsync(Entry("Mod"));
        await store.SetAsync(Entry("mod"));

        var entries = await store.LoadAsync();
        await Assert.That(entries.Count).IsEqualTo(1);
        await Assert.That(entries["MOD"].UniqueModName).IsEqualTo("mod");

        await store.RemoveAsync("MOD");

        await Assert.That(await store.LoadAsync()).IsEmpty();
    }
}