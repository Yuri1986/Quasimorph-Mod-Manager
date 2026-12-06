using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.Tests.Common.Dialogs.Services;

namespace QMM.Tests.Unit.Dialogs.WhenReportingBatchResult;

public class ForFailures
{
    private static readonly string Paragraph = Environment.NewLine + Environment.NewLine;

    private readonly RecordingDialogService _dialogs = new();
    private readonly BatchResultReporter _reporter;

    public ForFailures()
    {
        _reporter = new BatchResultReporter(_dialogs);
    }

    private static BatchReport Report(int succeeded, IReadOnlyList<string> warnings) => new(
        succeeded,
        "Installed 1 of 3 mods. These failed:",
        "Failed",
        "Finished",
        [new BatchFailure("A", "broken"), new BatchFailure("B", "gone")],
        warnings);

    [Test]
    public async Task NothingSucceeded_ListsOnlyTheFailures_UnderTheFailedTitle()
    {
        await _reporter.ReportAsync(Report(0, []));

        var dialog = _dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Title).IsEqualTo("Failed");
        await Assert.That(dialog.Message).IsEqualTo($"A: broken{Paragraph}B: gone");
        await Assert.That(dialog.Buttons).IsEquivalentTo([DialogTexts.CloseButton]);
    }

    [Test]
    public async Task SomeSucceeded_PutsTheLeadFirst_UnderTheSummaryTitle()
    {
        await _reporter.ReportAsync(Report(1, []));

        var dialog = _dialogs.Shown.Single();
        await Assert.That(dialog.Title).IsEqualTo("Finished");
        await Assert.That(dialog.Message).IsEqualTo($"Installed 1 of 3 mods. These failed:{Paragraph}A: broken{Paragraph}B: gone");
    }

    [Test]
    public async Task Warnings_FollowTheFailures()
    {
        await _reporter.ReportAsync(Report(0, ["Warning 1", "Warning 2"]));

        await Assert.That(_dialogs.Shown.Single().Message)
            .IsEqualTo($"A: broken{Paragraph}B: gone{Paragraph}Warning 1{Paragraph}Warning 2");
    }
}