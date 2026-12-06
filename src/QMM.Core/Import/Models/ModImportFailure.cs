namespace QMM.Core.Import.Models;

/// <summary>
/// Why an import failed, for callers that react to one reason in particular.
/// </summary>
public enum ModImportFailure
{
    /// <summary>
    /// Any reason without a value of its own; the message says it.
    /// </summary>
    Other,

    /// <summary>
    /// The archive or folder holds no <c>modmanifest.json</c>.
    /// </summary>
    NoManifest,
}