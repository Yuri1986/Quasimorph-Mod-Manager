using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Runs the SteamCMD in a folder, writes every output line to the log and recognises a start that failed for
/// missing libraries.
/// </summary>
public interface ISteamCmdProcess
{
    /// <summary>
    /// Runs SteamCMD from <paramref name="folder" /> with <paramref name="arguments" /> to completion.
    /// </summary>
    /// <param name="folder">The SteamCMD folder; also the working folder.</param>
    /// <param name="arguments">The arguments, one per item (<c>+login</c>, <c>anonymous</c>, ...).</param>
    /// <param name="onLine">Called with each output line, in order; calls never overlap.</param>
    /// <param name="cancellationToken">Kills SteamCMD.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<SteamCmdRunResult> RunAsync(
        string folder,
        IReadOnlyList<string> arguments,
        Action<string>? onLine,
        CancellationToken cancellationToken);
}