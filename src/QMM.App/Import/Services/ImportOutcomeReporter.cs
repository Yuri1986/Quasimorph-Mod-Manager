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
    /// The title of the error shown when nothing could be imported because of a failure.
    /// </summary>
    public const string ErrorTitle = "Can't import mods";

    /// <summary>
    /// The title of the summary shown when some mods failed or the installer has warnings, and of the summary after
    /// several archives or dropped paths unless all of them failed.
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
    public Task ReportAsync(IReadOnlyList<ImportOutcome> outcomes)
    {
        ArgumentNullException.ThrowIfNull(outcomes);
        return outcomes.Count switch
        {
            0 => Task.CompletedTask,
            1 => ReportOneAsync(outcomes[0]),
            _ => ReportSeveralAsync(outcomes),
        };
    }

    private Task ReportOneAsync(ImportOutcome outcome) => outcome switch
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

    // Shown even when everything installed: the user picked several files and is told what became of each.
    private Task ReportSeveralAsync(IReadOnlyList<ImportOutcome> outcomes)
    {
        var installed = new List<string>();
        var failed = new List<string>();
        var nothing = new List<string>();
        var warnings = new List<string>();
        foreach (var outcome in outcomes)
        {
            switch (outcome)
            {
                case ImportFailed failure:
                    failed.Add($"{failure.Name}: {failure.Error}");
                    break;
                case ImportFinished finished:
                    if (finished.Installed.Count > 0)
                    {
                        installed.Add($"{finished.Name}: {string.Join(", ", finished.Installed)}");
                    }
                    else if (finished.Failures.Count == 0)
                    {
                        nothing.Add(finished.Name);
                    }

                    failed.AddRange(finished.Failures.Select(failure => $"{finished.Name}, {failure.Title}: {failure.Error}"));
                    warnings.AddRange(finished.Warnings);
                    break;
                default:
                    nothing.Add(outcome.Name);
                    break;
            }
        }

        var lead = installed.Count == outcomes.Count
            ? $"All mods installed from all {outcomes.Count} archives"
            : $"Installed mods from {installed.Count} of {outcomes.Count}";
        var sections = new List<string> { Section(lead, installed) };
        if (failed.Count > 0)
        {
            sections.Add(Section("Failed", failed));
        }

        if (nothing.Count > 0)
        {
            sections.Add(Section("Nothing installed (no mod chosen, or cancelled)", nothing));
        }

        sections.AddRange(warnings);
        var text = string.Join(DialogTexts.Paragraph, sections);
        return failed.Count == 0
            ? _dialogs.ShowMessageAsync(SummaryTitle, text)
            : _dialogs.ShowErrorAsync(installed.Count == 0 ? ErrorTitle : SummaryTitle, text);
    }

    private static string Section(string heading, List<string> lines) =>
        lines.Count == 0 ? heading + "." : heading + ":" + Environment.NewLine + string.Join(Environment.NewLine, lines);
}