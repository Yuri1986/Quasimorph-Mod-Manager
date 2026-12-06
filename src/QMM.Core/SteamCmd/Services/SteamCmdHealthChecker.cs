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
public sealed class SteamCmdHealthChecker : ISteamCmdHealthChecker
{
    /// <summary>
    /// The hint for a SteamCMD that a fresh download repairs.
    /// </summary>
    public const string ReinstallHint = "Use \"Download SteamCMD\" to install it again.";

    private readonly IFileSystem _fileSystem;
    private readonly ISteamCmdPlatform _platform;
    private readonly ISteamCmdSelfUpdater _selfUpdater;
    private readonly ILogger<SteamCmdHealthChecker> _logger;

    public SteamCmdHealthChecker(
        IFileSystem fileSystem,
        ISteamCmdPlatform platform,
        ISteamCmdSelfUpdater selfUpdater,
        ILogger<SteamCmdHealthChecker> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(selfUpdater);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _platform = platform;
        _selfUpdater = selfUpdater;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SteamCmdCheckResult> CheckAsync(string folder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(folder);

        if (!_fileSystem.Path.IsPathFullyQualified(folder))
        {
            return Failed($"SteamCMD folder: {folder} isn't an absolute path", null);
        }

        if (!_fileSystem.File.Exists(_fileSystem.Path.Combine(folder, _platform.ExecutableName)))
        {
            return Failed($"{folder} doesn't contain {_platform.ExecutableName}.", ReinstallHint);
        }

        var run = await _selfUpdater.UpdateAsync(folder, cancellationToken).ConfigureAwait(false);
        if (run.Problem is { } problem)
        {
            return new SteamCmdCheckResult(problem.Hint is null ? problem with { Hint = ReinstallHint } : problem);
        }

        if (run.ExitCode != 0)
        {
            return Failed($"SteamCMD exited with code {run.ExitCode}. Its output is in the log.", ReinstallHint);
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("SteamCMD in {Folder} works", folder);
        }

        return new SteamCmdCheckResult(null);
    }

    private static SteamCmdCheckResult Failed(string message, string? hint) => new(new SteamCmdProblem(message, hint));
}