using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library.WhenShowingUpdates;

public class ForRows : LibraryViewModelTestBase
{
    private const string Folder = "1000001 Mod";
    private static readonly DateTimeOffset Baseline = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private LibrarySnapshot Library(DateTimeOffset? baseline)
    {
        var source = new WorkshopModSource(1000001);
        var mod = Fixture.Mod(Folder, "Mod", source, state: new ModStateEntry(Folder, "Mod", "Mod", source, baseline, FakeClock.DefaultStart));
        return new LibrarySnapshot([mod], null, []);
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

        Builder.UpdateStatuses.Apply(new ModUpdateCheckResult(
            [],
            new Dictionary<string, RemoteModVersion> { [Folder] = new(RemoteModVersionKind.Available, Baseline.AddDays(1)) },
            [], new HashSet<string>()));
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

    [Test]
    public async Task ARefreshRequest_ScansAgain()
    {
        _ = await RefreshedLibrary(Library(Baseline));
        var scans = Builder.LibraryLoader.LoadCount;

        Builder.RefreshRequests.Request();

        await Assert.That(Builder.LibraryLoader.LoadCount).IsEqualTo(scans + 1);
    }

    [Test]
    public async Task TheModsMenuItems_RunTheUpdateCommands()
    {
        var viewModel = Builder.Build();

        viewModel.ModsMenu.CheckForModUpdatesCommand.Execute(null);
        viewModel.ModsMenu.UpdateAllCommand.Execute(null);
        viewModel.ModsMenu.SyncAllUnknownCommand.Execute(null);

        await Assert.That(Builder.ModUpdateWorkflow.Calls).IsEquivalentTo(["Check", "UpdateAll", "SyncAllUnknown"]);
    }

    [Test]
    public async Task TheCurrentStep_ShowsInTheStatusBar_WhileACommandRuns()
    {
        Builder.ModUpdateWorkflow.ProgressSteps = ["Downloading 1 Workshop items with SteamCMD"];
        Builder.ModUpdateWorkflow.Gate = new TaskCompletionSource();
        var viewModel = Builder.Build();

        var running = viewModel.StatusBar.ModUpdates.CheckCommand.ExecuteAsync(null);

        await Assert.That(viewModel.StatusBar.ModUpdates.Progress).IsEqualTo("Downloading 1 Workshop items with SteamCMD · 0:00");
        Builder.Time.Advance(TimeSpan.FromSeconds(75));
        await Assert.That(viewModel.StatusBar.ModUpdates.Progress).IsEqualTo("Downloading 1 Workshop items with SteamCMD · 1:15");
        await Assert.That(viewModel.StatusBar.ModUpdates.IsBusy).IsTrue();
        Builder.ModUpdateWorkflow.Gate.SetResult();
        await running;
        await Assert.That(viewModel.StatusBar.ModUpdates.Progress).IsNull();
    }
}