using QMM.Core.Logging.Models;

namespace QMM.Core.Logging.Abstractions;

/// <summary>
/// Chooses the log folder: the Log folder setting, else <c>&lt;AppData&gt;/logs</c>, else none.
/// </summary>
public interface ILogTargetSelector
{
    /// <summary>
    /// Creates the folder if needed and checks that it is writable. Never throws.
    /// </summary>
    /// <param name="configuredFolder">The Log folder setting.</param>
    LogTarget Select(string? configuredFolder);
}