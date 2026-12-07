using QMM.App.Dialogs.Models;
using QMM.App.Queue.ViewModels;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Core.Shell.Exceptions;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Queue.WhenUsingQueuePanel;

public class ForCommands
{
    private static readonly DateTimeOffset Old = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset New = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly MainWindowViewModelBuilder _builder = new();
    private readonly LibraryFixture _fixture = new();

    private static QueueEntry Entry(ulong id, string title = "", DateTimeOffset? timeUpdated = null, string? error = null) =>
        new(new WorkshopModSource(id), title, timeUpdated, FakeClock.DefaultStart, error);

    private async Task<DownloadQueueViewModel> LoadedPanel()
    {
        var panel = _builder.Build().Queue;
        await panel.LoadAsync();
        return panel;
    }

    [Test]
    public async Task Loading_ShowsTheSavedEntries_WithTheirBadges()
    {
        var source = new WorkshopModSource(3469678797);
        _builder.UseLibrary(new LibrarySnapshot(
            [_fixture.Mod("3469678797 Mod Configuration Menu", "Crynano_ModConfigMenu", source,
                state: new ModStateEntry("3469678797 Mod Configuration Menu", "Mod Configuration Menu", "Crynano_ModConfigMenu", source, Old, Old))],
            null,
            []));
        _builder.Queue.With(Entry(3348894966, "Double Backpack Size"), Entry(3469678797, "Mod Configuration Menu", New), Entry(1, error: "Failure"));
        var main = _builder.Build();
        await main.Library.RefreshCommand.ExecuteAsync(null);

        await main.Queue.LoadAsync();

        await Assert.That(main.Queue.Entries.Select(row => row.StatusText)).IsEquivalentTo(["Queued", "Update available", "Failed"]);
        await Assert.That(main.Queue.Entries[0].IdText).IsEqualTo("3348894966");
        await Assert.That(main.Queue.Entries[0].AutomationId).IsEqualTo("Queue.Entry.3348894966");
        await Assert.That(main.Queue.Entries[2].Title).IsEqualTo("Workshop item 1");
        await Assert.That(main.Queue.Entries[2].Error).IsEqualTo("Failure");
        await Assert.That(main.Queue.IsEmpty).IsFalse();
    }

    [Test]
    public async Task TheSummary_CountsTheEntries()
    {
        _builder.Queue.With(Entry(3348894966), Entry(3469678797));

        var panel = await LoadedPanel();

        await Assert.That(panel.Summary).IsEqualTo("2 items · hides when empty");
    }

    [Test]
    public async Task AProblemWithQueueJson_BecomesAStatusNote()
    {
        _builder.Queue.Problem = "The download queue couldn't be read and starts empty.";
        var main = _builder.Build();

        await main.Queue.LoadAsync();

        await Assert.That(main.StatusBar.Notes).Contains("The download queue couldn't be read and starts empty.");
    }

    [Test]
    public async Task AProblemAfterAChange_ReplacesTheStatusNote_UntilItIsGone()
    {
        const string loadProblem = "The download queue couldn't be read and starts empty.";
        const string saveProblem = "The download queue couldn't be saved: The disk is full.";
        _builder.Queue.Problem = loadProblem;
        var main = _builder.Build();
        await main.Queue.LoadAsync();

        _builder.Queue.Problem = saveProblem;
        await _builder.Queue.AddAsync([Entry(1)]);

        await Assert.That(main.StatusBar.Notes).Contains(saveProblem);
        await Assert.That(main.StatusBar.Notes).DoesNotContain(loadProblem);

        _builder.Queue.Problem = null;
        await _builder.Queue.AddAsync([Entry(2)]);

        await Assert.That(main.StatusBar.Notes).DoesNotContain(saveProblem);
    }

    [Test]
    public async Task ARefreshedLibrary_UpdatesTheBadges()
    {
        _builder.Queue.With(Entry(3348894966));
        var main = _builder.Build();
        await main.Queue.LoadAsync();
        await Assert.That(main.Queue.Entries.Single().Status).IsEqualTo(QueueEntryStatus.Queued);

        _builder.UseLibrary(new LibrarySnapshot(
            [_fixture.Mod("3348894966 Double Backpack Size", "DoubleBackpackSize", new WorkshopModSource(3348894966))], null, []));
        await main.Library.RefreshCommand.ExecuteAsync(null);

        await Assert.That(main.Queue.Entries.Single().Status).IsEqualTo(QueueEntryStatus.Installed);
    }

    [Test]
    public async Task RemoveAndClear_ChangeTheQueue()
    {
        _builder.Queue.With(Entry(1), Entry(2), Entry(3));
        var panel = await LoadedPanel();

        await panel.RemoveCommand.ExecuteAsync(panel.Entries[1]);
        await Assert.That(panel.Entries.Select(row => row.IdText)).IsEquivalentTo(["1", "3"]);

        await panel.ClearCommand.ExecuteAsync(null);
        await Assert.That(panel.Entries).IsEmpty();
        await Assert.That(panel.IsEmpty).IsTrue();
        await Assert.That(panel.ClearCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task DownloadQueue_StaysAvailable_WithAnEmptyQueue()
    {
        var panel = await LoadedPanel();

        await Assert.That(panel.DownloadCommand.CanExecute(null)).IsTrue();
        await panel.DownloadCommand.ExecuteAsync(null);

        await Assert.That(_builder.DownloadQueue.RunCalls).IsEqualTo(1);
        await Assert.That(panel.Notice).IsEqualTo("The queue has nothing to download.");
    }

    [Test]
    public async Task ASuccessfulDownload_RefreshesTheLibrary_AndSaysWhatHappened()
    {
        _builder.DownloadQueue.Result = new QueueRunResult(["One"], [new InstallFailure("Two", "Failure")], [], []);
        var panel = await LoadedPanel();
        var scansBefore = _builder.LibraryLoader.LoadCount;

        await panel.DownloadCommand.ExecuteAsync(null);

        await Assert.That(_builder.LibraryLoader.LoadCount).IsEqualTo(scansBefore + 1);
        await Assert.That(panel.Notice).IsEqualTo("Installed 1 mods; 1 failed and stay in the queue.");
        await Assert.That(panel.IsBusy).IsFalse();
        await Assert.That(panel.Progress).IsNull();
    }

    [Test]
    public async Task ARefusedDownload_LeavesTheNoticeAlone()
    {
        _builder.DownloadQueue.Result = null;
        var panel = await LoadedPanel();

        await panel.DownloadCommand.ExecuteAsync(null);

        await Assert.That(panel.Notice).IsNull();
        await Assert.That(panel.HasNotice).IsFalse();
    }

    [Test]
    public async Task AddById_ShowsTheWorkflowsNotice()
    {
        _builder.AddToQueue.Notice = "Already queued: Double Backpack Size.";
        var main = _builder.Build();

        main.ModsMenu.AddByIdCommand.Execute(null);

        await Assert.That(_builder.AddToQueue.AddCalls).IsEqualTo(1);
        await Assert.That(main.Queue.Notice).IsEqualTo("Already queued: Double Backpack Size.");
        await Assert.That(main.Queue.HasNotice).IsTrue();
    }

    [Test]
    public async Task AddById_ChecksTheAddedItemsRequiredItems_AndAddsItsNotice()
    {
        _builder.AddToQueue.Notice = "Added 1 to the queue: Patch.";
        _builder.AddToQueue.AddedEntries.Add(Entry(3842888790, "Patch"));
        _builder.RequiredItems.Notice = "Added 1 to the queue: Base.";
        var main = _builder.Build();

        await main.Queue.AddByIdCommand.ExecuteAsync(null);

        await Assert.That(_builder.RequiredItems.Checked.Single().Single().WorkshopId).IsEqualTo(3842888790UL);
        await Assert.That(main.Queue.Notice).IsEqualTo("Added 1 to the queue: Patch. Added 1 to the queue: Base.");
    }

    [Test]
    public async Task AddById_AddToQueue_DownloadsNothing()
    {
        _builder.AddToQueue.Notice = "Added 1 item.";
        var main = _builder.Build();

        await main.Queue.AddByIdCommand.ExecuteAsync(null);

        await Assert.That(_builder.DownloadQueue.RunCalls).IsEqualTo(0);
    }

    [Test]
    public async Task AddById_AddAndDownloadAll_DownloadsTheQueue()
    {
        _builder.AddToQueue.Notice = "Added 1 item.";
        _builder.AddToQueue.DownloadNow = true;
        var main = _builder.Build();

        await main.Queue.AddByIdCommand.ExecuteAsync(null);

        await Assert.That(_builder.DownloadQueue.RunCalls).IsEqualTo(1);
        await Assert.That(main.Queue.IsBusy).IsFalse();
    }

    [Test]
    public async Task OpenPage_OpensTheWorkshopItemInTheWorkshopBrowser()
    {
        _builder.Queue.With(Entry(3348894966));
        var panel = await LoadedPanel();

        panel.OpenPageCommand.Execute(panel.Entries.Single());

        await Assert.That(_builder.Browser.Items).IsEquivalentTo([3348894966UL]);
    }

    [Test]
    public async Task OpenPage_OpensAGitHubEntrysReleasePage_InTheSystemBrowser()
    {
        _builder.Queue.With(
            new QueueEntry(new GitHubModSource("o", "r", "Mod-*.zip", "v1.0", null, false), "r", null, FakeClock.DefaultStart),
            new QueueEntry(new GitHubModSource("o", "p", "Mod-*.zip", "release/2", null, false, Pinned: true), "p", null, FakeClock.DefaultStart));
        var panel = await LoadedPanel();

        await panel.Entries[0].OpenPageCommand.ExecuteAsync(panel.Entries[0]);
        await panel.Entries[1].OpenPageCommand.ExecuteAsync(panel.Entries[1]);

        await Assert.That(_builder.Shell.Opened).IsEquivalentTo(
            ["https://github.com/o/r/releases", "https://github.com/o/p/releases/tag/release/2"]);
        await Assert.That(_builder.Browser.Items).IsEmpty();
    }

    [Test]
    public async Task OpenPage_ThatFails_ShowsTheErrorWithTheQueuesTitle()
    {
        _builder.Queue.With(
            new QueueEntry(new GitHubModSource("o", "r", "Mod-*.zip", "v1.0", null, false), "r", null, FakeClock.DefaultStart));
        _builder.Shell.Failure = new ShellLaunchException("No browser.");
        var panel = await LoadedPanel();

        await panel.Entries[0].OpenPageCommand.ExecuteAsync(panel.Entries[0]);

        var dialog = _builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Title).IsEqualTo(DownloadQueueViewModel.OpenPageErrorTitle);
        await Assert.That(dialog.Title).IsEqualTo("Can't open the page");
        await Assert.That(dialog.Message).IsEqualTo("No browser.");
        await Assert.That(dialog.Buttons).IsEquivalentTo(["Close"]);
    }

    [Test]
    public async Task AGitHubRow_ShowsOwnerRepoTagAndAsset_WithTheGitHubIcon()
    {
        _builder.Queue.With(new QueueEntry(
            new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "QM_SortToTabs.zip", "v1.5.2", null, false, Pinned: true),
            "QM_SortToTabs",
            null,
            FakeClock.DefaultStart,
            AssetName: "QM_SortToTabs.zip"));
        var panel = await LoadedPanel();

        var row = panel.Entries.Single();
        await Assert.That(row.IsGitHub).IsTrue();
        await Assert.That(row.IdText).IsEqualTo("NBKRedSpy/QM_SortToTabs · v1.5.2 (pinned) · QM_SortToTabs.zip");
        await Assert.That(row.AutomationId).IsEqualTo("Queue.Entry.NBKRedSpy/QM_SortToTabs");
    }

    [Test]
    public async Task TheMenu_RunsThePanelsCommands()
    {
        var main = _builder.Build();

        await Assert.That(main.ModsMenu.AddByIdCommand).IsSameReferenceAs(main.Queue.AddByIdCommand);
        await Assert.That(main.ModsMenu.ShowDownloadQueueCommand).IsSameReferenceAs(main.Queue.DownloadCommand);

        main.ModsMenu.OpenWorkshopBrowserCommand.Execute(null);
        await Assert.That(_builder.Browser.Shows).IsEqualTo(1);
    }
}