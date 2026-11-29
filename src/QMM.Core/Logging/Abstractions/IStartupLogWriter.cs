namespace QMM.Core.Logging.Abstractions;

/// <summary>
/// Writes the first entries of each run: version, OS, RID, .NET version and the effective settings.
/// </summary>
public interface IStartupLogWriter
{
    /// <summary>
    /// Writes the entries. Secrets appear only as set or not set.
    /// </summary>
    void Write();
}