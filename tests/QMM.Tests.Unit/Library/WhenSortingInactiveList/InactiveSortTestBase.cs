using QMM.App.Library.ViewModels;
using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Library.WhenSortingInactiveList;

/// <summary>
/// A library whose mods are all inactive: two Workshop mods QMM installed (with install and upload times), a GitHub
/// mod QMM installed (install time and release time), a mod installed by hand (no times), and a folder without a
/// manifest. Installed: Zulu day 1, Bravo day 2, Mike day 3. Published in another order, so the two date keys sort
/// differently: Bravo day -5, Mike day -3, Zulu day -1.
/// </summary>
public abstract class InactiveSortTestBase : LibraryViewModelTestBase
{
    protected static readonly DateTimeOffset Day = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    protected Task<LibraryViewModel> InactiveLibrary()
    {
        var mods = new[]
        {
            Fixture.WithoutManifest("Aardvark broken"),
            Fixture.Mod("Hand made", "HandMade"),
            Fixture.Mod("100 Zulu", "Zulu", new WorkshopModSource(100), state: State("100 Zulu", "Zulu", new WorkshopModSource(100), Day.AddDays(1), Day.AddDays(-1))),
            Fixture.Mod("200 Mike", "Mike", new WorkshopModSource(200), state: State("200 Mike", "Mike", new WorkshopModSource(200), Day.AddDays(3), Day.AddDays(-3))),
            Fixture.Mod("Bravo", "Bravo", new GitHubModSource("owner", "bravo", "*.zip", "v1", Day.AddDays(-5), false), state: State("Bravo", "Bravo", new GitHubModSource("owner", "bravo", "*.zip", "v1", Day.AddDays(-5), false), Day.AddDays(2), null)),
        };
        return RefreshedLibrary(Common.Library.Services.LibraryFixture.Snapshot(mods, new ModLoadOrder([], ["HandMade", "Zulu", "Mike", "Bravo"])));
    }

    // The author lookups run on the thread pool and the sort exposes no task for them; the immediate dispatcher runs
    // the rest inline. A lookup that never finishes fails here with a timeout, not later with a wrong order.
    protected static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!condition())
        {
            try
            {
                await Task.Delay(10, timeout.Token);
            }
            catch (OperationCanceledException exception)
            {
                throw new TimeoutException("The author lookup and the re-sort did not finish within 10 seconds.", exception);
            }
        }
    }

    protected static string Shown(LibraryViewModel library) => string.Join(",", library.Inactive.Rows.Select(row => row.Folder));

    private static ModStateEntry State(string folder, string unique, ModSource source, DateTimeOffset installedAt, DateTimeOffset? timeUpdated) =>
        new(folder, unique, unique, source, timeUpdated, installedAt);
}