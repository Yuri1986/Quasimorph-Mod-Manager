using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdHealthChecker" />: the folder must be absolute and hold the OS's executable, then
/// <see cref="ISteamCmdSelfUpdater" /> must end with exit code 0. Problems that a fresh download fixes carry the
/// "Download SteamCMD" hint; missing libraries keep the OS's hint.
/// </summary>
public sealed class SteamCmdHealthChecker(
    IFileSystem fileSystem,
    ISteamCmdPlatform platform,
    ISteamCmdSelfUpdater selfUpdater,
    ILogger<SteamCmdHealthChecker> logger) : ISteamCmdHealthChecker
{
    /// <summary>
    /// The hint for a SteamCMD that a fresh download repairs.
    /// </summary>
    public const string ReinstallHint = "Use \"Download SteamCMD\" to install it again.";

    /// <inheritdoc />
    public async Task<SteamCmdCheckResult> CheckAsync(string folder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(folder);

        if (!fileSystem.Path.IsPathFullyQualified(folder))
        {
            return Failed($"SteamCMD folder: {folder} isn't an absolute path", null);
        }

        if (!fileSystem.File.Exists(fileSystem.Path.Combine(folder, platform.ExecutableName)))
        {
            return Failed($"{folder} doesn't contain {platform.ExecutableName}.", ReinstallHint);
        }

        var run = await selfUpdater.UpdateAsync(folder, cancellationToken).ConfigureAwait(false);
        if (run.Problem is { } problem)
        {
            return new SteamCmdCheckResult(problem.Hint is null ? problem with { Hint = ReinstallHint } : problem);
        }

        if (run.ExitCode != 0)
        {
            return Failed($"SteamCMD exited with code {run.ExitCode}. Its output is in the log.", ReinstallHint);
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("SteamCMD in {Folder} works", folder);
        }

        return new SteamCmdCheckResult(null);
    }

    private static SteamCmdCheckResult Failed(string message, string? hint) => new(new SteamCmdProblem(message, hint));
}