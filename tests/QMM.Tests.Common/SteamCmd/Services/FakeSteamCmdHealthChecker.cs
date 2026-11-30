using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Tests.Common.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdHealthChecker" /> that records each folder and answers with <see cref="Problem" />. With
/// <see cref="Gate" /> set, it waits for the gate (or cancellation) before answering.
/// </summary>
public sealed class FakeSteamCmdHealthChecker : ISteamCmdHealthChecker
{
    private readonly List<string> _folders = [];

    /// <summary>
    /// The folders checked, in order.
    /// </summary>
    public IReadOnlyList<string> Folders => _folders;

    /// <summary>
    /// The problem to report, or <see langword="null" /> for a working SteamCMD.
    /// </summary>
    public SteamCmdProblem? Problem { get; set; }

    /// <summary>
    /// When set, the check waits for it before answering.
    /// </summary>
    public TaskCompletionSource? Gate { get; set; }

    /// <inheritdoc />
    public async Task<SteamCmdCheckResult> CheckAsync(string folder, CancellationToken cancellationToken)
    {
        _folders.Add(folder);
        if (Gate is not null)
        {
            await Gate.Task.WaitAsync(cancellationToken);
        }

        return new SteamCmdCheckResult(Problem);
    }
}