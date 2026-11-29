namespace QMM.App.Logging.Abstractions;

/// <summary>
/// Logs exceptions nobody caught: on the UI thread, in unobserved tasks and in the process.
/// </summary>
public interface IUnhandledExceptionLogger
{
    /// <summary>
    /// Starts listening. Disposing the implementation stops it.
    /// </summary>
    void Attach();
}