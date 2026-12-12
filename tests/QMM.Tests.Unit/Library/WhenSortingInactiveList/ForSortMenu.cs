using QMM.App.Library.ViewModels;
using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Library.WhenSortingInactiveList;

/// <summary>
/// Issue #177: the sort menu above the Inactive list reads and saves <c>inactiveSort</c> in <c>settings.json</c>,
/// sorts the list at once, and looks up authors only when sorting by author.
/// </summary>
public class ForSortMenu : InactiveSortTestBase
{
    [Test]
    public async Task WithNothingSaved_TheListIsSortedByName_AndTheMenuShowsIt()
    {
        var library = await InactiveLibrary();
        var sort = Builder.BuildInactiveSort(library);

        await sort.StartAsync();

        await Assert.That(library.Inactive.Sort).IsSameReferenceAs(sort);
        await Assert.That(Shown(library)).IsEqualTo("Bravo,Hand made,200 Mike,100 Zulu,Aardvark broken");
        await Assert.That(sort.Label).IsEqualTo("Name, A to Z");
        await Assert.That(sort.Options.Single(option => option.IsChecked).AutomationId).IsEqualTo("Library.Inactive.Sort.Name.Ascending");
        await Assert.That(Builder.Authors.Requests).IsEmpty();
    }

    [Test]
    public async Task TheSavedOrder_AppliesAtStart()
    {
        Builder.Settings.Current = new SettingsFile { InactiveSort = new InactiveListSort { Key = ModSortKey.Installed, Direction = SortDirection.Descending } };
        var library = await InactiveLibrary();
        var sort = Builder.BuildInactiveSort(library);

        await sort.StartAsync();

        await Assert.That(Shown(library)).IsEqualTo("200 Mike,Bravo,100 Zulu,Hand made,Aardvark broken");
        await Assert.That(sort.Label).IsEqualTo("Installed, newest first");
    }

    [Test]
    public async Task AnUnreadableFile_SortsByName()
    {
        Builder.Settings.Failure = new IOException("locked");
        var library = await InactiveLibrary();
        var sort = Builder.BuildInactiveSort(library);

        await sort.StartAsync();

        await Assert.That(sort.Order).IsEqualTo(ModSortOrder.Default);
        await Assert.That(library.Inactive.Sort).IsNotNull();
    }

    [Test]
    public async Task Choosing_SortsAtOnce_AndSavesTheChoice()
    {
        var library = await InactiveLibrary();
        var sort = Builder.BuildInactiveSort(library);
        await sort.StartAsync();

        sort.Options.Single(option => option.Label == "Updated, oldest first").ChooseCommand.Execute(sort.Options.Single(option => option.Label == "Updated, oldest first"));

        await Assert.That(Shown(library)).IsEqualTo("Bravo,200 Mike,100 Zulu,Hand made,Aardvark broken");
        await Assert.That(Builder.Settings.Current.InactiveSort!.Key).IsEqualTo(ModSortKey.Updated);
        await Assert.That(Builder.Settings.Current.InactiveSort!.Direction).IsEqualTo(SortDirection.Ascending);
        await Assert.That(sort.Options.Count(option => option.IsChecked)).IsEqualTo(1);
    }

    [Test]
    public async Task TheOrder_LastsThroughARescan()
    {
        var library = await InactiveLibrary();
        var sort = Builder.BuildInactiveSort(library);
        await sort.StartAsync();
        await sort.ChooseAsync(new ModSortOrder(ModSortKey.Name, SortDirection.Descending));

        await library.RefreshCommand.ExecuteAsync(null);

        await Assert.That(Shown(library)).IsEqualTo("100 Zulu,200 Mike,Hand made,Bravo,Aardvark broken");
    }

    [Test]
    public async Task SortingByAuthor_LooksUpTheInactiveModsOnce_AndSortsByTheirNames()
    {
        var library = await InactiveLibrary();
        Builder.Authors.Respond = (mod, _) => Task.FromResult<ModAuthor?>(mod.Folder switch
        {
            "100 Zulu" => new ModAuthor("carol", null),
            "200 Mike" => new ModAuthor("Alice", null),
            "Bravo" => new ModAuthor("owner", null),
            _ => null,
        });
        var sort = Builder.BuildInactiveSort(library);
        await sort.StartAsync();

        await sort.ChooseAsync(new ModSortOrder(ModSortKey.Author, SortDirection.Ascending));
        await WaitUntilAsync(() => !sort.IsLookingUpAuthors && Shown(library).StartsWith("200 Mike", StringComparison.Ordinal));
        await library.RefreshCommand.ExecuteAsync(null);

        await Assert.That(Shown(library)).IsEqualTo("200 Mike,100 Zulu,Bravo,Hand made,Aardvark broken");
        await Assert.That(Builder.Authors.Requests.Count).IsEqualTo(5);
        await Assert.That(sort.Label).IsEqualTo("Author, A to Z");
    }

    // The author lookups run on the thread pool and the sort exposes no task for them; the immediate dispatcher runs
    // the rest inline. A lookup that never finishes fails here with a timeout, not later with a wrong order.
    private static async Task WaitUntilAsync(Func<bool> condition)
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
}