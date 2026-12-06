using QMM.Core.Library.Models;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.Library.WhenRefreshingLibrary;

/// <summary>
/// A refresh asked for while a scan runs (an update, sync or removal finished meanwhile) isn't dropped: one more scan
/// runs after the current one.
/// </summary>
public class ForRequestsDuringAScan : LibraryViewModelTestBase
{
    private LibrarySnapshot Before() => LibraryFixture.Snapshot([Fixture.Mod("A", "A"), Fixture.Mod("B", "B")]);

    private LibrarySnapshot After() => LibraryFixture.Snapshot([Fixture.Mod("B", "B")]);

    [Test]
    public async Task ARequest_RunsOneMoreScanAfterIt_WithTheFreshFolder()
    {
        var library = await RefreshedLibrary(Before());
        var hold = Builder.LibraryLoader.HoldNextLoad();
        var refresh = library.RefreshCommand.ExecuteAsync(null);

        Builder.LibraryLoader.Snapshot = After();
        Builder.RefreshRequests.Request();
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(2).Because("the request waits for the running scan");
        hold.SetResult();
        await refresh;

        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(3);
        await Assert.That(Folders(library)).IsEqualTo("B");
        await Assert.That(library.IsScanning).IsFalse();
    }

    [Test]
    public async Task SeveralRequests_ShareOneMoreScan()
    {
        var library = await RefreshedLibrary(Before());
        var hold = Builder.LibraryLoader.HoldNextLoad();
        var refresh = library.RefreshCommand.ExecuteAsync(null);

        Builder.RefreshRequests.Request();
        Builder.RefreshRequests.Request();
        Builder.RefreshRequests.Request();
        hold.SetResult();
        await refresh;

        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(3);
    }

    [Test]
    public async Task NoRequest_RunsNoMoreScans()
    {
        var library = await RefreshedLibrary(Before());
        var hold = Builder.LibraryLoader.HoldNextLoad();
        var refresh = library.RefreshCommand.ExecuteAsync(null);

        hold.SetResult();
        await refresh;

        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(2);
    }

    [Test]
    public async Task ARemovalMeanwhile_ReturnsOnceTheLibraryShowsIt()
    {
        var library = await RefreshedLibrary(Before());
        var hold = Builder.LibraryLoader.HoldNextLoad();
        var refresh = library.RefreshCommand.ExecuteAsync(null);

        Builder.LibraryLoader.Snapshot = After();
        var remove = Row(library, "A").RemoveCommand.ExecuteAsync(null);
        await Assert.That(remove.IsCompleted).IsFalse().Because("its scan runs after the current one");
        hold.SetResult();
        await refresh;
        await remove;

        await Assert.That(Folders(library)).IsEqualTo("B");
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(3);
    }

    [Test]
    public async Task ARequestDuringCleanUp_ScansAfterIt()
    {
        var library = await RefreshedLibrary(Before());
        var hold = Builder.LibraryLoader.HoldNextLoad();
        var cleanUp = library.CleanUpCommand.ExecuteAsync(null);

        Builder.LibraryLoader.Snapshot = After();
        Builder.RefreshRequests.Request();
        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(2).Because("Clean up's own scan is running");
        hold.SetResult();
        await cleanUp;

        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(3);
        await Assert.That(Folders(library)).IsEqualTo("B");
        await Assert.That(library.IsScanning).IsFalse();
    }
}