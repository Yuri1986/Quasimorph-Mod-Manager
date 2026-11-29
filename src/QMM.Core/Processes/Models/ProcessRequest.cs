namespace QMM.Core.Processes.Models;

/// <summary>
/// A process to start.
/// </summary>
/// <param name="FileName">The executable, as a full path or a name found on <c>PATH</c>.</param>
/// <param name="Arguments">The arguments, passed one by one without shell quoting.</param>
/// <param name="WorkingDirectory">The working folder, or <see langword="null" /> for the current one.</param>
/// <param name="EnvironmentOverrides">
/// Environment variables to set (or remove, when the value is <see langword="null" />) for the child process only.
/// </param>
public sealed record ProcessRequest(
    string FileName,
    IReadOnlyList<string> Arguments,
    string? WorkingDirectory = null,
    IReadOnlyDictionary<string, string?>? EnvironmentOverrides = null);