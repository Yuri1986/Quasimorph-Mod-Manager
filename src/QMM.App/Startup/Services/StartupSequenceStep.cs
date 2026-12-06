using Microsoft.Extensions.Logging;

using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Models;

namespace QMM.App.Startup.Services;

/// <summary>
/// The last startup step: the startup sequence (<see cref="IStartupSequence" />). <c>--exit-after-startup</c> (smoke
/// tests) skips it.
/// </summary>
public sealed class StartupSequenceStep : IStartupStep
{
    private readonly IStartupSequence _sequence;
    private readonly StartupOptions _options;
    private readonly ILogger<StartupSequenceStep> _logger;

    public StartupSequenceStep(IStartupSequence sequence, StartupOptions options, ILogger<StartupSequenceStep> logger)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _sequence = sequence;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "startup sequence";

    /// <inheritdoc />
    public bool RunsAfterFirstRunWizard => false;

    /// <inheritdoc />
    public Task RunAsync(CancellationToken cancellationToken = default)
    {
        if (_options.ExitAfterStartup)
        {
            _logger.LogDebug("Skipped the startup sequence: QMM exits after startup");
            return Task.CompletedTask;
        }

        return _sequence.RunAsync(cancellationToken);
    }
}