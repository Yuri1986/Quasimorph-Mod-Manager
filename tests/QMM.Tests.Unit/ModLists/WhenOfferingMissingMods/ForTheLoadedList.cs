using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.Dialogs.Models;
using QMM.App.ModLists.Models;
using QMM.App.ModLists.Services;
using QMM.App.ModLists.ViewModels;
using QMM.Core.GitHub.Services;
using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;
using QMM.Core.Storage.Services;

namespace QMM.Tests.Unit.ModLists.WhenOfferingMissingMods;

/// <summary>
/// Spec "Mod lists", Missing mods: a not-installed mod stays in a loaded list until the user chooses "Remove from list"
/// in the offer, which takes exactly the entries it showed out of the list and saves it; "Queue for download", "Not now"
/// and closing the offer keep them.
/// </summary>
public class ForTheLoadedList : ModListMenuTestBase
{
    private static readonly ModListEntry Installed = new("DoubleBackpackSize", "Double Backpack", WorkshopId: 3348894966);
    private static readonly ModListEntry Gone = new("Gone", "Gone mod", WorkshopId: 123);
    private static readonly ModListEntry Hunger = new("ShowHunger", "Show Hunger");
    private static readonly ModListEntry Tabs = new("Tabs", "Sort to tabs", GitHubRepository: "owner/tabs");
    private static readonly ModListEntry Manual = new("Manual", "Hand made");

    private readonly FakeLogger<ModListSwitchWorkflow> _logger = new();

    private CurrentListTracker _tracker = null!;

    // "Shared": two installed mods between three that aren't installed, loaded from the menu once the offer is answered.
    private async Task<ModListMenuViewModel> LoadShared(object? answer)
    {
        var shared = new ModList("Shared", [Installed, Gone, Hunger, Tabs, Manual]);
        Builder.ModLists.Document = new ModListsDocument("Default", [List("Default", SavedActive), shared]);
        Library = await RefreshedLibrary(Fixture.ExistingInstall());
        var session = new ModListSession(Builder.ModLists, NullLogger<ModListSession>.Instance);
        var menu = Builder.BuildModLists(Library, session, logger: _logger);
        _tracker = Builder.BuildCurrentListTracker(session);
        await menu.LoadAsync();
        if (answer is not null)
        {
            Builder.Dialogs.Answer(answer);
        }

        await menu.LoadListCommand.ExecuteAsync(menu.Lists[1]);
        return menu;
    }

    private IReadOnlyList<ModListEntry> Stored() => Builder.ModLists.Document.Lists.Single(list => list.Name == "Shared").Mods;

    [Test]
    public async Task RemoveFromList_SavesTheListWithoutTheMissingEntries_InstalledOnesUntouched()
    {
        await LoadShared(MissingModsChoice.RemoveFromList);

        await Assert.That(Stored()).IsEquivalentTo([Installed, Hunger], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Builder.ModLists.Document.Current).IsEqualTo("Shared");
    }

    [Test]
    public async Task RemoveFromList_ClearsTheTrackersMissingNames()
    {
        await LoadShared(MissingModsChoice.RemoveFromList);

        await Assert.That(_tracker.MissingNames).IsEmpty();
    }

    [Test]
    public async Task RemoveFromList_KeepsTheEntriesOut_ThroughTheNextApply()
    {
        await LoadShared(MissingModsChoice.RemoveFromList);

        Row(Library, "ShowHunger").MoveUpCommand.Execute(null);
        await Library.SaveCommand.ExecuteAsync(null);

        await Assert.That(Stored().Select(entry => entry.UniqueModName))
            .IsEquivalentTo(["ShowHunger", "DoubleBackpackSize"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task RemoveFromList_QueuesNothing()
    {
        await LoadShared(MissingModsChoice.RemoveFromList);

        await Assert.That(Builder.AddToQueue.AddCalls).IsEqualTo(0);
    }

    [Test]
    public async Task RemoveFromList_LogsTheListAndTheCount()
    {
        await LoadShared(MissingModsChoice.RemoveFromList);

        var entry = _logger.Collector.GetSnapshot().Single(record => record.Message.StartsWith("Removed", StringComparison.Ordinal));
        await Assert.That(entry.Level).IsEqualTo(LogLevel.Information);
        await Assert.That(entry.Message).IsEqualTo("Removed 3 missing mods from the mod list Shared");
    }

    [Test]
    public async Task RemoveFromList_WhenTheFileCantBeWritten_ShowsTheError_AndTheListChangesForThisRun()
    {
        Builder.Dialogs.Showing = dialog =>
        {
            if (dialog.Title == "Mods missing")
            {
                Builder.ModLists.Failure = new IOException("disk full");
            }
        };

        var menu = await LoadShared(MissingModsChoice.RemoveFromList);

        var error = Builder.Dialogs.Shown[^1];
        await Assert.That(error.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(error.Title).IsEqualTo("Can't save the mod lists");
        await Assert.That(menu.Lists[1].CountText).IsEqualTo("2 mods");
        await Assert.That(Stored().Count).IsEqualTo(5);
    }

    [Test]
    public async Task RemoveFromList_AfterAFileThatCouldntBeRead_ChangesTheListForThisRun_WithoutWritingTheFile()
    {
        Builder.ModLists.LoadResult = new ModListsLoadResult(ModListsDocument.Empty, ModListsLoadStatus.Unreadable, "The file is locked.");
        Library = await RefreshedLibrary(Fixture.ExistingInstall());
        var menu = Builder.BuildModLists(Library, logger: _logger);
        await menu.LoadAsync();
        var folder = Builder.FileSystem.Path.Combine(Builder.FileSystem.Path.GetTempPath(), "qmm-import");
        Builder.FileSystem.Directory.CreateDirectory(folder);
        var path = Builder.FileSystem.Path.Combine(folder, "shared.json");
        await new ModListFiles(Builder.FileSystem, new AtomicFileWriter(Builder.FileSystem), new GitHubUrls())
            .ExportAsync(path, new ModList("Shared", [Installed, Gone]));
        Builder.FilePicker.Answer(path);
        Builder.Dialogs.Answer(OutOfStepListChoice.LoadWithoutSaving).Answer(MissingModsChoice.RemoveFromList);

        await menu.ImportCommand.ExecuteAsync(null);

        await Assert.That(menu.Lists.Single(list => list.Name == "Shared").CountText).IsEqualTo("1 mod");
        await Assert.That(Builder.ModLists.SaveCount).IsEqualTo(0);
        await Assert.That(Builder.Dialogs.Shown.Any(dialog => dialog.Kind == DialogKind.Error)).IsFalse();
    }

    [Test]
    public async Task NotNow_KeepsTheEntries()
    {
        await LoadShared("Not now");

        await Assert.That(Stored()).IsEquivalentTo([Installed, Gone, Hunger, Tabs, Manual], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(_tracker.MissingNames).IsEquivalentTo(["Gone", "Tabs", "Manual"]);
        await Assert.That(Builder.AddToQueue.AddCalls).IsEqualTo(0);
    }

    [Test]
    public async Task ClosingTheOffer_KeepsTheEntries()
    {
        await LoadShared(null);

        await Assert.That(Builder.Dialogs.Shown.Single().Title).IsEqualTo("Mods missing");
        await Assert.That(Stored()).IsEquivalentTo([Installed, Gone, Hunger, Tabs, Manual], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(_tracker.MissingNames).IsEquivalentTo(["Gone", "Tabs", "Manual"]);
    }

    [Test]
    public async Task QueueForDownload_QueuesTheDownloadable_AndKeepsTheEntries()
    {
        await LoadShared(MissingModsChoice.QueueForDownload);

        await Assert.That(Builder.AddToQueue.Inputs.Single().Select(input => input.Text))
            .IsEquivalentTo(["123", "https://github.com/owner/tabs"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Stored()).IsEquivalentTo([Installed, Gone, Hunger, Tabs, Manual], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(_logger.Collector.GetSnapshot().Any(record => record.Message.StartsWith("Removed", StringComparison.Ordinal))).IsFalse();
    }
}