using QMM.Core.Library.Models;
using QMM.Tests.Common.AppData.Services;

namespace QMM.Tests.Unit.Library.WhenStoringState;

/// <summary>
/// IModStateStore.UpdateAsync changes one entry in place and writes nothing when there is nothing to change.
/// </summary>
public class ForUpdate : LibraryTestBase
{
    private static readonly DateTimeOffset Installed = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    private static ModStateEntry Entry(string folder) =>
        new(folder, folder, folder, new ManualModSource(), null, Installed);

    [Test]
    public async Task TheChangedEntryIsStoredAndReturned()
    {
        using var store = CreateStateStore();
        await store.SetAsync(Entry("Mod"));
        await store.SetAsync(Entry("Other"));

        var stored = await store.UpdateAsync("Mod", entry => entry with { Title = "Renamed" });

        await Assert.That(stored).IsEqualTo(Entry("Mod") with { Title = "Renamed" });
        var entries = await store.LoadAsync();
        await Assert.That(entries["Mod"].Title).IsEqualTo("Renamed");
        await Assert.That(entries["Other"]).IsEqualTo(Entry("Other"));
    }

    [Test]
    public async Task TheEntryKeepsItsFolder()
    {
        using var store = CreateStateStore();
        await store.SetAsync(Entry("Mod"));

        var stored = await store.UpdateAsync("Mod", entry => entry with { Folder = "Elsewhere" });

        await Assert.That(stored!.Folder).IsEqualTo("Mod");
        await Assert.That((await store.LoadAsync()).Keys).IsEquivalentTo(["Mod"]);
    }

    [Test]
    public async Task WhereTheOsIgnoresCase_TheStoredFolderNameIsKept()
    {
        Location = new FixedAppDataLocation(Path.GetTempPath()) { PathComparison = StringComparison.OrdinalIgnoreCase };
        using var store = CreateStateStore();
        await store.SetAsync(Entry("Mod"));

        var stored = await store.UpdateAsync("MOD", entry => entry with { Title = "Renamed" });

        await Assert.That(stored!.Folder).IsEqualTo("Mod");
        await Assert.That((await store.LoadAsync()).Single().Value.Title).IsEqualTo("Renamed");
    }

    [Test]
    public async Task AMissingEntryOrNoChange_WritesNothing()
    {
        using var store = CreateStateStore();
        await store.SetAsync(Entry("Mod"));
        var earlier = FileSystem.File.GetLastWriteTimeUtc(StateFile).AddDays(-1);
        FileSystem.File.SetLastWriteTimeUtc(StateFile, earlier);
        var calls = 0;

        var missing = await store.UpdateAsync("Missing", entry =>
        {
            calls++;
            return entry;
        });
        var unchanged = await store.UpdateAsync("Mod", _ => null);

        await Assert.That(missing).IsNull();
        await Assert.That(unchanged).IsNull();
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(FileSystem.File.GetLastWriteTimeUtc(StateFile)).IsEqualTo(earlier);
    }
}