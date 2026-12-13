using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Import.Abstractions;
using QMM.App.Import.Models;

namespace QMM.App.Import.Services;

/// <summary>
/// <see cref="IImportOutcomeReporter" /> through <see cref="IDialogService" /> and <see cref="IBatchResultReporter" />.
/// </summary>
public sealed class ImportOutcomeReporter : IImportOutcomeReporter
{
    /// <summary>
    /// The title of the error shown when nothing could be imported.
    /// </summary>
    public const string ErrorTitle = "Can't import mods";

    /// <summary>
    /// The title of the summary shown when some mods failed or the installer has warnings.
    /// </summary>
    public const string SummaryTitle = "Import finished";

    private readonly IDialogService _dialogs;
    private readonly IBatchResultReporter _batches;

    public ImportOutcomeReporter(IDialogService dialogs, IBatchResultReporter batches)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(batches);
        _dialogs = dialogs;
        _batches = batches;
    }

    /// <inheritdoc />
    public Task ReportAsync(ImportOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        return outcome switch
        {
            ImportFailed failed => _dialogs.ShowErrorAsync(ErrorTitle, failed.Error),
            ImportFinished finished => _batches.ReportAsync(new BatchReport(
                finished.Installed.Count,
                $"Installed {finished.Installed.Count} of {finished.Selected} mods. These failed:",
                ErrorTitle,
                SummaryTitle,
                finished.Failures,
                finished.Warnings)),
            _ => Task.CompletedTask,
        };
    }
}