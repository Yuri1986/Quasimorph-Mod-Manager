using Microsoft.Extensions.Logging;

using QMM.App.Startup.Abstractions;

namespace QMM.App.Startup.Services;

/// <summary>
/// <see cref="IStartupCoordinator" /> over the registered <see cref="IStartupStep" />s. Each step is awaited before
/// the next starts, so two steps never scan the mods folder at the same time. A step's exception is logged with the
/// step's name and doesn't stop the steps after it.
/// </summary>
public sealed class StartupCoordinator : IStartupCoordinator
{
    private readonly IReadOnlyList<IStartupStep> _steps;
    private readonly ILogger<StartupCoordinator> _logger;

    public StartupCoordinator(IEnumerable<IStartupStep> steps, ILogger<StartupCoordinator> logger)
    {
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(logger);
        _steps = [.. steps];
        _logger = logger;
    }

    /// <inheritdoc />
    public Task RunAsync(CancellationToken cancellationToken = default) => RunStepsAsync(_steps, cancellationToken);

    /// <inheritdoc />
    public Task RunAfterFirstRunWizardAsync(CancellationToken cancellationToken = default) =>
        RunStepsAsync([.. _steps.Where(step => step.RunsAfterFirstRunWizard)], cancellationToken);

    private async Task RunStepsAsync(IReadOnlyList<IStartupStep> steps, CancellationToken cancellationToken)
    {
        foreach (var step in steps)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("The startup steps were cancelled before {StartupStep}", step.Name);
                }

                return;
            }

            try
            {
                await step.RunAsync(cancellationToken);
            }
            catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
            {
                // Swallowed on purpose (review PA-D7): the startup sequence is a "never throws" entry point run from the
                // main window's Opened handler, and the token is only cancelled when QMM exits; the loop's check above
                // then ends the sequence before the next step.
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug(exception, "The startup step {StartupStep} was cancelled", step.Name);
                }
            }
            catch (Exception exception)
            {
                // Startup goes on: one failing step mustn't keep the others from running or end the app.
                _logger.LogError(exception, "The startup step {StartupStep} failed", step.Name);
            }
        }
    }
}