using System.IO.Abstractions;
using System.Text;

using Microsoft.Extensions.Logging;

using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdProcess" /> on <see cref="IProcessRunner" />. Each output line is logged as Information, so it
/// reaches the log pane and the log file. SteamCMD writes UTF-8 (its localized lines and the paths in its result
/// lines), so its output is decoded as UTF-8 on every OS rather than with the Windows console code page.
/// </summary>
public sealed class SteamCmdProcess : ISteamCmdProcess
{
    private readonly IProcessRunner _processRunner;
    private readonly IFileSystem _fileSystem;
    private readonly SteamCmdPlatform _platform;
    private readonly ISteamCmdMissingLibraryDetector _missingLibraryDetector;
    private readonly ILogger<SteamCmdProcess> _logger;

    public SteamCmdProcess(
        IProcessRunner processRunner,
        IFileSystem fileSystem,
        SteamCmdPlatform platform,
        ISteamCmdMissingLibraryDetector missingLibraryDetector,
        ILogger<SteamCmdProcess> logger)
    {
        ArgumentNullException.ThrowIfNull(processRunner);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(missingLibraryDetector);
        ArgumentNullException.ThrowIfNull(logger);
        _processRunner = processRunner;
        _fileSystem = fileSystem;
        _platform = platform;
        _missingLibraryDetector = missingLibraryDetector;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SteamCmdRunResult> RunAsync(
        string folder,
        IReadOnlyList<string> arguments,
        Action<string>? onLine,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(arguments);

        var executable = _fileSystem.Path.Combine(folder, _platform.ExecutableName);
        var missingLibrary = false;
        void OnOutput(ProcessOutputLine line)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("SteamCMD: {Line}", line.Text);
            }

            if (_platform.MissingLibraryHint is not null && _missingLibraryDetector.IsMissingLibrary(line.Text))
            {
                missingLibrary = true;
            }

            onLine?.Invoke(line.Text);
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Running {Executable} {Arguments}", executable, string.Join(' ', arguments));
        }

        int exitCode;
        try
        {
            exitCode = await _processRunner
                .RunAsync(new ProcessRequest(executable, arguments, folder, OutputEncoding: Encoding.UTF8), OnOutput, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (ProcessStartException exception)
        {
            _logger.LogError(exception, "SteamCMD couldn't be started from {Folder}", folder);
            return new SteamCmdRunResult(
                null,
                new SteamCmdProblem($"SteamCMD couldn't be started: {exception.Message}"));
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("SteamCMD exited with code {ExitCode}", exitCode);
        }

        // A loader message counts only when the run failed: a run that exits with 0 has started, so a stray line
        // that looks like the loader's (in a mod title, say) never stops the run's later batches.
        if (missingLibrary && exitCode != 0)
        {
            _logger.LogWarning("SteamCMD can't start: system libraries are missing");
            return new SteamCmdRunResult(
                exitCode,
                new SteamCmdProblem("SteamCMD can't start because system libraries are missing.", _platform.MissingLibraryHint));
        }

        return new SteamCmdRunResult(exitCode, null);
    }
}