namespace QMM.Core.Processes.Models;

/// <summary>
/// One line written by a child process.
/// </summary>
/// <param name="Stream">The stream the line came from.</param>
/// <param name="Text">The line without its line ending.</param>
public sealed record ProcessOutputLine(ProcessOutputStream Stream, string Text);