namespace QMM.Core.Logging.Abstractions;

/// <summary>
/// Runs the logging steps of startup: the first entries, then the retention cleanup.
/// </summary>
public interface ILoggingStartup
{
    /// <summary>
    /// Runs the steps. Never throws, so logging can't stop QMM from starting.
    /// </summary>
    void Run();
}