using Microsoft.Extensions.Logging;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdSelfUpdater" /> on <see cref="ISteamCmdProcess" />. A run that couldn't start (or hit missing
/// libraries) isn't repeated.
/// </summary>
public sealed class SteamCmdSelfUpdater(ISteamCmdProcess steamCmd, ILogger<SteamCmdSelfUpdater> logger)
    : ISteamCmdSelfUpdater
{
    /// <inheritdoc />
    public async Task<SteamCmdRunResult> UpdateAsync(string folder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(folder);

        var run = await steamCmd.RunAsync(folder, ["+quit"], null, cancellationToken).ConfigureAwait(false);
        if (run.Problem is not null || run.ExitCode == 0)
        {
            return run;
        }

        // steamcmd.exe ends its self-update with exit code 7 and needs a second start (seen on windows-latest).
        logger.LogWarning("SteamCMD's first run exited with code {ExitCode}; running it once more", run.ExitCode);
        run = await steamCmd.RunAsync(folder, ["+quit"], null, cancellationToken).ConfigureAwait(false);
        if (run.Problem is null && run.ExitCode != 0)
        {
            logger.LogError("SteamCMD's second run exited with code {ExitCode}", run.ExitCode);
        }

        return run;
    }
}