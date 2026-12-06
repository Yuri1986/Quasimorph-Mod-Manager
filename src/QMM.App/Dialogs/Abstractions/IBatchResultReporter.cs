using QMM.App.Dialogs.Models;

namespace QMM.App.Dialogs.Abstractions;

/// <summary>
/// Shows the end of a batch: an error that lists the failures (after "N of M succeeded" when some did) followed by the
/// warnings, or a message with the warnings alone, or nothing.
/// </summary>
public interface IBatchResultReporter
{
    /// <summary>
    /// Shows <paramref name="report" />: with failures, an error titled <see cref="BatchReport.FailedTitle" /> when
    /// nothing succeeded, else <see cref="BatchReport.SummaryTitle" /> with <see cref="BatchReport.Lead" /> first;
    /// with warnings only, a message titled <see cref="BatchReport.SummaryTitle" />; otherwise nothing.
    /// </summary>
    Task ReportAsync(BatchReport report);
}