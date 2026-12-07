using QMM.Core.Library.Models;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library.WhenStoringState;

public class ForRoundTrip : LibraryTestBase
{
    [Test]
    public async Task MissingFile_GivesNoEntries()
    {
        using var store = CreateStateStore();

        await Assert.That(await store.LoadAsync()).IsEmpty();
    }

    [Test]
    public async Task EverySourceKind_SurvivesSaveAndLoad()
    {
        var updated = new DateTimeOffset(2025, 6, 7, 8, 9, 10, TimeSpan.Zero);
        var workshop = new ModStateEntry(
            "3348894966 Double Backpack Size", "Double Backpack Size", "DoubleBackpack",
            new WorkshopModSource(3348894966), updated, FakeClock.DefaultStart);
        var github = Entry("SomeGitHubMod", new GitHubModSource("owner", "repo", "*.zip", "v1.2.0", updated, true));
        var archive = Entry("SomeArchiveMod", new ArchiveModSource("mod.zip", new string('a', 64), updated));
        var manual = Entry("MCM", new ManualModSource());

        using (var store = CreateStateStore())
        {
            foreach (var entry in new[] { workshop, github, archive, manual })
            {
                await store.SetAsync(entry);
            }
        }

        using var reloaded = CreateStateStore();
        var entries = await reloaded.LoadAsync();

        await Assert.That(entries.Count).IsEqualTo(4);
        await Assert.That(entries[workshop.Folder]).IsEqualTo(workshop);
        await Assert.That(entries[github.Folder]).IsEqualTo(github);
        await Assert.That(entries[archive.Folder]).IsEqualTo(archive);
        await Assert.That(entries[manual.Folder]).IsEqualTo(manual);
    }

    [Test]
    public async Task TheFileNamesEachSourceKind()
    {
        using var store = CreateStateStore();
        await store.SetAsync(Entry("3348894966", new WorkshopModSource(3348894966)));
        await store.SetAsync(Entry("MCM", new ManualModSource()));

        var json = FileSystem.File.ReadAllText(StateFile);

        await Assert.That(json).Contains("\"schemaVersion\": 1");
        await Assert.That(json).Contains("\"kind\": \"workshop\"");
        await Assert.That(json).Contains("\"workshopId\": 3348894966");
        await Assert.That(json).Contains("\"kind\": \"manual\"");
        await Assert.That(json).Contains("\"timeUpdated\": null");
    }

    [Test]
    public async Task Remove_DropsOnlyThatEntry()
    {
        using var store = CreateStateStore();
        await store.SetAsync(Entry("A", new ManualModSource()));
        await store.SetAsync(Entry("B", new ManualModSource()));

        await store.RemoveAsync("A");

        await Assert.That((await store.LoadAsync()).Keys).IsEquivalentTo(["B"]);
    }

    [Test]
    public async Task FolderNames_MatchIgnoringCase_WhereTheOsDoes()
    {
        Location = new FixedAppDataLocation(Path.GetTempPath()) { PathComparison = StringComparison.OrdinalIgnoreCase };
        using var store = CreateStateStore();
        await store.SetAsync(Entry("MCM", new ManualModSource()));
        await store.SetAsync(Entry("mcm", new WorkshopModSource(3469678797)));

        var entries = await store.LoadAsync();

        await Assert.That(entries.Count).IsEqualTo(1);
        await Assert.That(entries["Mcm"].Source).IsEqualTo(new WorkshopModSource(3469678797));
    }

    [Test]
    public async Task ConcurrentSets_AreAllKept()
    {
        using var store = CreateStateStore();

        await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(index => store.SetAsync(Entry($"Mod{index}", new ManualModSource()))));

        await Assert.That((await store.LoadAsync()).Count).IsEqualTo(20);
    }
}