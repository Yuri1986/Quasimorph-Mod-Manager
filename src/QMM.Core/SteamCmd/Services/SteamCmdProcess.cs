using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdProcess" /> on <see cref="IProcessRunner" />. Each output line is logged as Information, so it
/// reaches the log pane and the log file.
/// </summary>
public sealed class SteamCmdProcess(
    IProcessRunner processRunner,
    IFileSystem fileSystem,
    ISteamCmdPlatform platform,
    ISteamCmdMissingLibraryDetector missingLibraryDetector,
    ILogger<SteamCmdProcess> logger) : ISteamCmdProcess
{
    /// <inheritdoc />
    public async Task<SteamCmdRunResult> RunAsync(
        string folder,
        IReadOnlyList<string> arguments,
        Action<string>? onLine,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(arguments);

        var executable = fileSystem.Path.Combine(folder, platform.ExecutableName);
        var missingLibrary = false;
        void OnOutput(ProcessOutputLine line)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("SteamCMD: {Line}", line.Text);
            }

            if (platform.MissingLibraryHint is not null && missingLibraryDetector.IsMissingLibrary(line.Text))
            {
                missingLibrary = true;
            }

            onLine?.Invoke(line.Text);
        }

        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug("Running {Executable} {Arguments}", executable, string.Join(' ', arguments));
        }

        int exitCode;
        try
        {
            exitCode = await processRunner
                .RunAsync(new ProcessRequest(executable, arguments, folder), OnOutput, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (ProcessStartException exception)
        {
            logger.LogError(exception, "SteamCMD couldn't be started from {Folder}", folder);
            return new SteamCmdRunResult(
                null,
                new SteamCmdProblem($"SteamCMD couldn't be started: {exception.Message}"));
        }

        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug("SteamCMD exited with code {ExitCode}", exitCode);
        }

        if (missingLibrary)
        {
            logger.LogWarning("SteamCMD can't start: system libraries are missing");
            return new SteamCmdRunResult(
                exitCode,
                new SteamCmdProblem("SteamCMD can't start because system libraries are missing.", platform.MissingLibraryHint));
        }

        return new SteamCmdRunResult(exitCode, null);
    }
}