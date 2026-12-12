using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library.WhenShowingUpdates;

public class ForRows : LibraryViewModelTestBase
{
    private const string Folder = "1000001 Mod";
    private static readonly DateTimeOffset Baseline = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private LibrarySnapshot Library(DateTimeOffset? baseline, ModLoadOrder? loadOrder = null)
    {
        var source = new WorkshopModSource(1000001);
        var mod = Fixture.Mod(Folder, "Mod", source, state: new ModStateEntry(Folder, "Mod", "Mod", source, baseline, FakeClock.DefaultStart));
        return new LibrarySnapshot([mod], loadOrder, []);
    }

    [Test]
    public async Task AnInactiveMod_ShowsItsUpdateStatus_NotDisabled()
    {
        Builder.UpdateStatuses.Apply(LibraryFixture.UpdateCheckFound(Folder, new RemoteModVersion(RemoteModVersionKind.Available, Baseline.AddDays(1))));

        var library = await RefreshedLibrary(Library(Baseline, new ModLoadOrder(["Mod"], ["Mod"])));
        var row = Row(library, Folder);

        await Assert.That(row.IsActive).IsFalse();
        await Assert.That(row.StatusText).IsEqualTo("Update available");
        await Assert.That(row.DetailsStatusText).IsEqualTo("Update available");
        await Assert.That(row.CanUpdate).IsTrue();
    }

    [Test]
    public async Task AnInactiveModWithAnUnknownBaseline_OffersSync()
    {
        var library = await RefreshedLibrary(Library(null, new ModLoadOrder(["Mod"], ["Mod"])));
        var row = Row(library, Folder);

        await Assert.That(row.IsActive).IsFalse();
        await Assert.That(row.CanSync).IsTrue();
    }

    [Test]
    public async Task AnUnknownBaseline_OffersSync_WhichRunsTheSyncCommand()
    {
        var library = await RefreshedLibrary(Library(null));
        var row = Row(library, Folder);

        await Assert.That(row.CanSync).IsTrue();
        await Assert.That(row.CanUpdate).IsFalse();
        await row.SyncCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModUpdateWorkflow.Calls).IsEquivalentTo([$"Sync:{Folder}"]);
    }

    [Test]
    public async Task ACheckThatFindsANewerVersion_TurnsTheRowToUpdateAvailable_WithUpdate()
    {
        var library = await RefreshedLibrary(Library(Baseline));
        var row = Row(library, Folder);
        await Assert.That(row.StatusText).IsEqualTo("Up to date");

        Builder.UpdateStatuses.Apply(LibraryFixture.UpdateCheckFound(Folder, new RemoteModVersion(RemoteModVersionKind.Available, Baseline.AddDays(1))));
        await row.UpdateCommand.ExecuteAsync(null);

        await Assert.That(row.StatusText).IsEqualTo("Update available");
        await Assert.That(row.CanUpdate).IsTrue();
        await Assert.That(Builder.ModUpdateWorkflow.Calls).IsEquivalentTo([$"Update:{Folder}"]);
    }

    [Test]
    public async Task SyncAndUpdate_AreDisabled_WhileAnUpdateCommandRuns()
    {
        var updates = Builder.BuildModUpdates();
        Builder.UseLibrary(Library(null));
        var library = Builder.BuildLibrary(updates);
        await library.RefreshCommand.ExecuteAsync(null);
        var row = Row(library, Folder);
        library.Inactive.Select([row]);
        Builder.ModUpdateWorkflow.Gate = new TaskCompletionSource();

        var running = updates.CheckCommand.ExecuteAsync(null);

        await Assert.That(row.SyncCommand.CanExecute(null)).IsFalse();
        await Assert.That(library.SyncInactiveCommand.CanExecute(null)).IsFalse();
        Builder.ModUpdateWorkflow.Gate.SetResult();
        await running;
        await Assert.That(row.SyncCommand.CanExecute(null)).IsTrue();
        await Assert.That(library.SyncInactiveCommand.CanExecute(null)).IsTrue();
    }
}