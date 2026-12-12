using Microsoft.Extensions.Logging;

using QMM.App.Shell.Models;
using QMM.Core.Logging.Models;

namespace QMM.Tests.Unit.Shell.WhenCopyingOrExportingLog;

public class ForFilteredEntries : LogPaneTestBase
{
    private static readonly string ExportFolder = Path.Combine(Path.GetTempPath(), "qmm-log-export");

    [Test]
    public async Task CopyWritesTheShownEntriesOldestFirst()
    {
        Builder.LogFeed.Add(Entry("one", LogLevel.Warning));
        Builder.LogFeed.Add(Entry("skipped"));
        Builder.LogFeed.Add(new LogFeedEntry(DateTimeOffset.UnixEpoch, LogLevel.Warning, "Test", "two", "Boom"));
        using var pane = Pane();
        pane.Filter = LogFilter.Warnings;

        await pane.CopyCommand.ExecuteAsync(null);

        var time = pane.Entries[0].Time;
        await Assert.That(Builder.Clipboard.Text).IsEqualTo(string.Join(
            Environment.NewLine, $"{time} WRN one", $"{time} WRN two", "Boom"));
    }

    [Test]
    public async Task CopyWithoutClipboardSaysWhy()
    {
        Builder.Clipboard.IsAvailable = false;
        using var pane = Pane();

        await pane.CopyCommand.ExecuteAsync(null);

        await Assert.That(Builder.Dialogs.Shown.Single().Title).IsEqualTo("Can't copy the log");
    }

    [Test]
    public async Task ExportSavesTheSameTextAsCopy()
    {
        var path = Path.Combine(ExportFolder, "out.log");
        Builder.FileSystem.Directory.CreateDirectory(ExportFolder);
        Builder.FilePicker.Answer(path);
        Builder.LogFeed.Add(Entry("hello"));
        using var pane = Pane();

        await pane.ExportCommand.ExecuteAsync(null);

        await Assert.That(Builder.FileSystem.File.ReadAllText(path))
            .IsEqualTo(pane.FilteredText() + Environment.NewLine);
    }

    [Test]
    public async Task ExportSuggestsADatedTextFile()
    {
        using var pane = Pane();

        await pane.ExportCommand.ExecuteAsync(null);

        var date = Builder.Clock.UtcNow.ToLocalTime().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        await Assert.That(Builder.FilePicker.SuggestedNames).IsEquivalentTo([$"qmm-log-{date}.txt"]);
    }

    [Test]
    public async Task CancelledExportWritesNothing()
    {
        var filesBefore = Builder.FileSystem.AllFiles.ToList();
        using var pane = Pane();

        await pane.ExportCommand.ExecuteAsync(null);

        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
        await Assert.That(Builder.FileSystem.AllFiles).IsEquivalentTo(filesBefore);
    }
}