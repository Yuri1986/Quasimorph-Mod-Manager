using Microsoft.Extensions.Logging;

using QMM.App.ModUpdates.Abstractions;
using QMM.App.Setup.Abstractions;
using QMM.App.Startup.Abstractions;

namespace QMM.App.Startup.Services;

/// <summary>
/// <see cref="IFirstRunWizardFollowUp" /> that runs the startup steps that follow a finished wizard
/// (<see cref="IStartupCoordinator.RunAfterFirstRunWizardAsync" />), which log their own failures, and then offers to
/// sync the mods with an unknown baseline that the wizard's settings made visible
/// (<see cref="IFoundModsSyncOffer" />, issue #136).
/// </summary>
public sealed class FirstRunWizardFollowUp : IFirstRunWizardFollowUp
{
    private readonly Func<IStartupCoordinator> _coordinator;
    private readonly Func<IFoundModsSyncOffer> _syncOffer;
    private readonly ILogger<FirstRunWizardFollowUp> _logger;

    /// <param name="coordinator">
    /// Creates the coordinator when the wizard has finished. A factory, because the coordinator's steps lead back to
    /// the wizard opener (library → guard → Settings window opener → wizard opener; startup sequence → first-run check
    /// → wizard opener), which needs this follow-up.
    /// </param>
    /// <param name="syncOffer">
    /// Gets the sync offer when the wizard has finished. A factory for the same reason (mod updates → guard →
    /// Settings window opener → wizard opener).
    /// </param>
    /// <param name="logger">Logs a failed sync offer.</param>
    public FirstRunWizardFollowUp(
        Func<IStartupCoordinator> coordinator,
        Func<IFoundModsSyncOffer> syncOffer,
        ILogger<FirstRunWizardFollowUp> logger)
    {
        ArgumentNullException.ThrowIfNull(coordinator);
        ArgumentNullException.ThrowIfNull(syncOffer);
        ArgumentNullException.ThrowIfNull(logger);
        _coordinator = coordinator;
        _syncOffer = syncOffer;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        await _coordinator().RunAfterFirstRunWizardAsync(cancellationToken);
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        try
        {
            await _syncOffer().OfferSyncAfterSetupAsync(cancellationToken);
        }
        catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
        {
            // Swallowed on purpose (review PA-D7): this is a "never throws" entry point whose callers (startup, Settings'
            // "Run first-run wizard") go on regardless, and the token is only cancelled when QMM exits, so nothing is
            // left to stop.
            _logger.LogDebug(exception, "The offer to sync the existing mods was cancelled");
        }
        catch (Exception exception)
        {
            // The wizard's caller (startup, or Settings' "Run first-run wizard") goes on regardless.
            _logger.LogError(exception, "Offering to sync the existing mods after the first-run wizard failed");
        }
    }
}