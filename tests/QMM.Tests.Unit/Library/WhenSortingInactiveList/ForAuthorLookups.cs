using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.Library.Services;
using QMM.App.Library.ViewModels;
using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.Library.WhenSortingInactiveList;

/// <summary>
/// Spec "Library view", sorting the Inactive list by author: an author found is kept for the run; a lookup that failed
/// sorts by what the details panel shows meanwhile and is asked again with the next lookup, when a mod comes into the
/// list. A start that didn't finish can be repeated.
/// </summary>
public class ForAuthorLookups : InactiveSortTestBase
{
    [Test]
    public async Task AFailedLookup_SortsByItsFallback_AndIsAskedAgainWhenAModComesIn()
    {
        var library = await InactiveLibrary();
        Builder.Authors.RespondWithLookup = (mod, _) => Task.FromResult(mod.Folder switch
        {
            "100 Zulu" => new ModAuthorLookup(new ModAuthor("aaron", null), ModAuthorLookupStatus.Failed),
            "200 Mike" => new ModAuthorLookup(new ModAuthor("Mallory", null), ModAuthorLookupStatus.Answered),
            _ => new ModAuthorLookup(null, ModAuthorLookupStatus.Answered),
        });
        var sort = Builder.BuildInactiveSort(library);
        await sort.StartAsync();

        await sort.ChooseAsync(new ModSortOrder(ModSortKey.Author, SortDirection.Ascending));
        await WaitUntilAsync(() => !sort.IsLookingUpAuthors && Shown(library).StartsWith("100 Zulu", StringComparison.Ordinal));
        await library.RefreshCommand.ExecuteAsync(null);
        await Assert.That(Asked("100 Zulu")).IsEqualTo(1);

        var snapshot = Builder.LibraryLoader.Snapshot;
        Builder.UseLibrary(LibraryFixture.Snapshot(
            [.. snapshot.Mods, Fixture.Mod("Yankee", "Yankee")],
            new ModLoadOrder([.. snapshot.LoadOrder!.Order, "Yankee"], [.. snapshot.LoadOrder.Disabled, "Yankee"])));
        await library.RefreshCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => !sort.IsLookingUpAuthors && Asked("100 Zulu") == 2);

        await Assert.That(Shown(library)).IsEqualTo("100 Zulu,200 Mike,Bravo,Hand made,Yankee,Aardvark broken");
        await Assert.That(Asked("200 Mike")).IsEqualTo(1);
        await Assert.That(Asked("Bravo")).IsEqualTo(1);
    }

    [Test]
    public async Task TheInactiveMods_AreLookedUpTogether()
    {
        var library = await InactiveLibrary();
        var sort = Builder.BuildInactiveSort(library);
        await sort.StartAsync();

        await sort.ChooseAsync(new ModSortOrder(ModSortKey.Author, SortDirection.Ascending));
        await WaitUntilAsync(() => !sort.IsLookingUpAuthors && Builder.Authors.Requests.Count == 5);

        await Assert.That(Builder.Authors.Batches.Single().Select(mod => mod.Folder)).IsEquivalentTo(
            ["Aardvark broken", "Bravo", "Hand made", "200 Mike", "100 Zulu"]);
    }

    [Test]
    public async Task AStartThatWasCancelled_CanBeRepeated()
    {
        var library = await InactiveLibrary();
        var sort = Builder.BuildInactiveSort(library);
        Builder.Settings.Failure = new OperationCanceledException();
        await Assert.That(async () => await sort.StartAsync()).Throws<OperationCanceledException>();

        Builder.Settings.Failure = null;
        await sort.StartAsync();

        await Assert.That(library.Inactive.Sort).IsSameReferenceAs(sort);
    }

    [Test]
    public async Task ACancellation_IsPassedOn_NotLoggedAsAnError()
    {
        // The lookup passes no token, so this can't happen by the resolver's contract; were it to, the cancellation
        // goes on to the context that started the lookup instead of becoming an error entry.
        var library = await InactiveLibrary();
        Builder.Authors.RespondWithLookup = (_, _) => Task.FromException<ModAuthorLookup>(new OperationCanceledException());
        var logger = new FakeLogger<InactiveSortViewModel>();
        var sort = new InactiveSortViewModel(library, Builder.Settings, new ModRowOrdering(), Builder.Authors, Builder.Dispatcher, logger);
        await sort.StartAsync();
        var context = new RecordingSynchronizationContext();
        var previous = SynchronizationContext.Current;
        Task choose;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            choose = sort.ChooseAsync(new ModSortOrder(ModSortKey.Author, SortDirection.Ascending));
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }

        await choose;
        await WaitUntilAsync(() => !sort.IsLookingUpAuthors && context.Exceptions.Count > 0);

        await Assert.That(context.Exceptions.Single()).IsTypeOf<OperationCanceledException>();
        await Assert.That(logger.Collector.GetSnapshot().Where(record => record.Level >= LogLevel.Error)).IsEmpty();
    }

    private int Asked(string folder) => Builder.Authors.Requests.Count(mod => mod.Folder == folder);

    // Runs what is posted at once and keeps what it throws: an async void method passes its exception on this way.
    private sealed class RecordingSynchronizationContext : SynchronizationContext
    {
        private readonly List<Exception> _exceptions = [];

        public IReadOnlyList<Exception> Exceptions
        {
            get
            {
                lock (_exceptions)
                {
                    return [.. _exceptions];
                }
            }
        }

        public override void Post(SendOrPostCallback d, object? state)
        {
            try
            {
                d(state);
            }
            catch (Exception exception)
            {
                lock (_exceptions)
                {
                    _exceptions.Add(exception);
                }
            }
        }
    }
}