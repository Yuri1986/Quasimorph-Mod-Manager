using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;

namespace QMM.App.Dialogs.Services;

/// <summary>
/// <see cref="IBatchResultReporter" /> through <see cref="IDialogService" />, with a blank line between the lead, each
/// failure and each warning.
/// </summary>
public sealed class BatchResultReporter : IBatchResultReporter
{
    private readonly IDialogService _dialogs;

    public BatchResultReporter(IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        _dialogs = dialogs;
    }

    /// <inheritdoc />
    public async Task ReportAsync(BatchReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        if (report.Failures.Count > 0)
        {
            var failures = string.Join(DialogTexts.Paragraph, report.Failures.Select(failure => $"{failure.Title}: {failure.Error}"));
            var text = report.Succeeded == 0 ? failures : report.Lead + DialogTexts.Paragraph + failures;
            if (report.Warnings.Count > 0)
            {
                text += DialogTexts.Paragraph + string.Join(DialogTexts.Paragraph, report.Warnings);
            }

            await _dialogs.ShowErrorAsync(report.Succeeded == 0 ? report.FailedTitle : report.SummaryTitle, text);
        }
        else if (report.Warnings.Count > 0)
        {
            await _dialogs.ShowMessageAsync(report.SummaryTitle, string.Join(DialogTexts.Paragraph, report.Warnings));
        }
    }
}