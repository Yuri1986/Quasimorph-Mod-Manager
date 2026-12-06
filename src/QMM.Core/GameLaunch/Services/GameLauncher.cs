using System.Globalization;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.Core.GameLaunch.Abstractions;
using QMM.Core.GameLaunch.Exceptions;
using QMM.Core.GameLaunch.Models;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Core.Settings.Models;

namespace QMM.Core.GameLaunch.Services;

/// <summary>
/// <see cref="IGameLauncher" /> that runs the launch command in the game folder and watches it briefly for an early
/// failure.
/// </summary>
public sealed class GameLauncher : IGameLauncher
{
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly ILaunchCommandParser _parser;
    private readonly IDefaultLaunchCommandProvider _defaults;
    private readonly IProcessRunner _processRunner;
    private readonly GameLaunchOptions _options;
    private readonly TimeProvider _time;
    private readonly ILogger<GameLauncher> _logger;

    public GameLauncher(
        IOptionsMonitor<QmmSettings> settings,
        ILaunchCommandParser parser,
        IDefaultLaunchCommandProvider defaults,
        IProcessRunner processRunner,
        GameLaunchOptions options,
        TimeProvider time,
        ILogger<GameLauncher> logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(defaults);
        ArgumentNullException.ThrowIfNull(processRunner);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);
        _settings = settings;
        _parser = parser;
        _defaults = defaults;
        _processRunner = processRunner;
        _options = options;
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task LaunchAsync(CancellationToken cancellationToken = default)
    {
        var current = _settings.CurrentValue;
        var gameFolder = current.GameFolder;
        if (string.IsNullOrWhiteSpace(gameFolder))
        {
            throw new GameLaunchException("Game folder: not set.");
        }

        var request = CreateRequest(current.LaunchCommand, gameFolder);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Launching the game: {Program} in {Folder}", request.FileName, gameFolder);
        }

        try
        {
            // The game isn't cancelled with the caller: cancelling would kill it.
            var run = _processRunner.RunAsync(request, null, CancellationToken.None);
            var finished = await Task.WhenAny(run, Task.Delay(_options.EarlyExitWait, _time, cancellationToken)).ConfigureAwait(false);
            if (finished != run)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return;
            }

            var exitCode = await run.ConfigureAwait(false);
            if (exitCode != 0)
            {
                throw new GameLaunchException(string.Create(
                    CultureInfo.InvariantCulture,
                    $"{request.FileName} stopped right away with exit code {exitCode}."));
            }
        }
        catch (ProcessStartException exception)
        {
            throw new GameLaunchException($"Couldn't start {request.FileName}: {exception.Message}", exception);
        }
    }

    private ProcessRequest CreateRequest(string? launchCommand, string gameFolder)
    {
        if (string.IsNullOrWhiteSpace(launchCommand))
        {
            return _defaults.Create(gameFolder)
                ?? throw new GameLaunchException(
                    "This system can't run the game folder's build directly. Set a Launch command in the settings, "
                    + "for example the command your launcher (Heroic, Lutris, Wine) uses to start Quasimorph.");
        }

        IReadOnlyList<string> parts;
        try
        {
            parts = _parser.Split(launchCommand);
        }
        catch (FormatException exception)
        {
            throw new GameLaunchException($"Launch command: {exception.Message}", exception);
        }

        return new ProcessRequest(parts[0], [.. parts.Skip(1)], gameFolder);
    }
}