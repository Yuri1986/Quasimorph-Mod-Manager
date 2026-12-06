using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.Tests.Common.Dialogs.Services;

namespace QMM.Tests.Unit.Dialogs.WhenReportingBatchResult;

public class ForWarningsOnly
{
    private readonly RecordingDialogService _dialogs = new();
    private readonly BatchResultReporter _reporter;

    public ForWarningsOnly()
    {
        _reporter = new BatchResultReporter(_dialogs);
    }

    [Test]
    public async Task ShowsAMessageWithTheWarnings_UnderTheSummaryTitle()
    {
        await _reporter.ReportAsync(new BatchReport(2, "lead", "Failed", "Finished", [], ["Warning 1", "Warning 2"]));

        var dialog = _dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(dialog.Title).IsEqualTo("Finished");
        await Assert.That(dialog.Message).IsEqualTo("Warning 1" + DialogTexts.Paragraph + "Warning 2");
    }

    [Test]
    public async Task WithoutWarnings_ShowsNothing()
    {
        await _reporter.ReportAsync(new BatchReport(2, "lead", "Failed", "Finished", [], []));

        await Assert.That(_dialogs.Shown).IsEmpty();
    }
}