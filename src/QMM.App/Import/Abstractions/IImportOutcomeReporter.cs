using QMM.App.Import.Models;

namespace QMM.App.Import.Abstractions;

/// <summary>
/// Tells the user what an import did, once it has finished.
/// </summary>
public interface IImportOutcomeReporter
{
    /// <summary>
    /// Shows the outcome of importing one archive, folder or dropped path: the error when it couldn't be read, nothing
    /// when no mod was chosen, and the failures and warnings of its mods otherwise.
    /// </summary>
    Task ReportAsync(ImportOutcome outcome);
}