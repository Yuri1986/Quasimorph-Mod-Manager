namespace QMM.App.Dialogs.Models;

/// <summary>
/// What a batch (an update, an import, the download queue) did, for <c>IBatchResultReporter</c>.
/// </summary>
/// <param name="Succeeded">How many items succeeded.</param>
/// <param name="Lead">The sentence before the failures when some items succeeded, for example "Installed 2 of 3 mods.
/// These failed:".</param>
/// <param name="FailedTitle">The error's title when nothing succeeded.</param>
/// <param name="SummaryTitle">The title when some items succeeded, or when there are only warnings.</param>
/// <param name="Failures">The items that failed.</param>
/// <param name="Warnings">The warnings, shown after the failures.</param>
public sealed record BatchReport(
    int Succeeded,
    string Lead,
    string FailedTitle,
    string SummaryTitle,
    IReadOnlyList<BatchFailure> Failures,
    IReadOnlyList<string> Warnings);