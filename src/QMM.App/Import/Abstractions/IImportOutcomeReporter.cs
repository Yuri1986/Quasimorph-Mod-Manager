using QMM.App.Import.Models;

namespace QMM.App.Import.Abstractions;

/// <summary>
/// Tells the user what an import did, once it has finished.
/// </summary>
public interface IImportOutcomeReporter
{
    /// <summary>
    /// Shows what importing the archives, the folder or the dropped paths did, after the last one. For one: the error
    /// when it couldn't be read, nothing when no mod was chosen, and the failures and warnings of its mods otherwise.
    /// For several: one summary naming what was installed from each, which failed and why, and which installed nothing.
    /// </summary>
    Task ReportAsync(IReadOnlyList<ImportOutcome> outcomes);
}