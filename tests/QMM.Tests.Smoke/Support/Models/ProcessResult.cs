namespace QMM.Tests.Smoke.Support.Models;

/// <summary>
/// The outcome of a finished child process.
/// </summary>
public sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);