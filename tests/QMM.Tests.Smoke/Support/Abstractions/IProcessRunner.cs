using QMM.Tests.Smoke.Support.Models;

namespace QMM.Tests.Smoke.Support.Abstractions;

/// <summary>
/// Runs a child process to completion and captures its output.
/// </summary>
public interface IProcessRunner
{
    /// <summary>
    /// Runs <paramref name="fileName" /> with <paramref name="arguments" />, killing it after <paramref name="timeout" />.
    /// </summary>
    Task<ProcessResult> RunAsync(
        string fileName,
        IEnumerable<string> arguments,
        TimeSpan timeout,
        string? workingDirectory = null);
}