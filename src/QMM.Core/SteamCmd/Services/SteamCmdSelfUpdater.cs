using Microsoft.Extensions.Logging;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdSelfUpdater" /> on <see cref="ISteamCmdProcess" />. A run that couldn't start (or hit missing
/// libraries) isn't repeated.
/// </summary>
public sealed class SteamCmdSelfUpdater : ISteamCmdSelfUpdater
{
    private readonly ISteamCmdProcess _steamCmd;
    private readonly ILogger<SteamCmdSelfUpdater> _logger;

    public SteamCmdSelfUpdater(ISteamCmdProcess steamCmd, ILogger<SteamCmdSelfUpdater> logger)
    {
        ArgumentNullException.ThrowIfNull(steamCmd);
        ArgumentNullException.ThrowIfNull(logger);
        _steamCmd = steamCmd;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SteamCmdRunResult> UpdateAsync(string folder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(folder);

        var run = await _steamCmd.RunAsync(folder, ["+quit"], null, cancellationToken).ConfigureAwait(false);
        if (run.Problem is not null || run.ExitCode == 0)
        {
            return run;
        }

        // steamcmd.exe ends its self-update with exit code 7 and needs a second start (seen on windows-latest).
        _logger.LogWarning("SteamCMD's first run exited with code {ExitCode}; running it once more", run.ExitCode);
        run = await _steamCmd.RunAsync(folder, ["+quit"], null, cancellationToken).ConfigureAwait(false);
        if (run.Problem is null && run.ExitCode != 0)
        {
            _logger.LogError("SteamCMD's second run exited with code {ExitCode}", run.ExitCode);
        }

        return run;
    }
}