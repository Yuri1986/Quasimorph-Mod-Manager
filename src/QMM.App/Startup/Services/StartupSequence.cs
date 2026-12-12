using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.App.ModUpdates.ViewModels;
using QMM.App.SelfUpdate.Abstractions;
using QMM.App.Setup.Abstractions;
using QMM.App.Startup.Abstractions;
using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.Installer.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.App.Startup.Services;

/// <summary>
/// <see cref="IStartupSequence" /> on <see cref="IFirstRunCheck" />, <see cref="IStartupSelfUpdateCheck" /> and
/// <see cref="ModUpdatesViewModel" /> (whose step shows in the status bar). The settings are read after the wizard,
/// so switches changed there count. Right after a self-update restart, "Updated to &lt;version&gt;" comes before step 2.
/// First of all, the version in the installer's entry is brought up to date (<see cref="IInstallerEntryVersionSync" />)
/// and QMM's own desktop entries are pointed at the running copy (<see cref="IDesktopIntegration" />).
/// </summary>
public sealed class StartupSequence : IStartupSequence
{
    private readonly IInstallerEntryVersionSync _installerEntry;
    private readonly IDesktopIntegration _desktopIntegration;
    private readonly IFirstRunCheck _firstRun;
    private readonly IUpdatedToNotice _updatedTo;
    private readonly IStartupSelfUpdateCheck _selfUpdate;
    private readonly ModUpdatesViewModel _modUpdates;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly ILogger<StartupSequence> _logger;

    public StartupSequence(
        IInstallerEntryVersionSync installerEntry,
        IDesktopIntegration desktopIntegration,
        IFirstRunCheck firstRun,
        IUpdatedToNotice updatedTo,
        IStartupSelfUpdateCheck selfUpdate,
        ModUpdatesViewModel modUpdates,
        IOptionsMonitor<QmmSettings> settings,
        ILogger<StartupSequence> logger)
    {
        ArgumentNullException.ThrowIfNull(installerEntry);
        ArgumentNullException.ThrowIfNull(desktopIntegration);
        ArgumentNullException.ThrowIfNull(firstRun);
        ArgumentNullException.ThrowIfNull(updatedTo);
        ArgumentNullException.ThrowIfNull(selfUpdate);
        ArgumentNullException.ThrowIfNull(modUpdates);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(logger);
        _installerEntry = installerEntry;
        _desktopIntegration = desktopIntegration;
        _firstRun = firstRun;
        _updatedTo = updatedTo;
        _selfUpdate = selfUpdate;
        _modUpdates = modUpdates;
        _settings = settings;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        // Each stage checks the token first: once QMM exits, nothing new starts on services being disposed.
        cancellationToken.ThrowIfCancellationRequested();
        _installerEntry.Sync();
        await _desktopIntegration.RefreshAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await _firstRun.RunAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await _updatedTo.ShowAsync();
        cancellationToken.ThrowIfCancellationRequested();

        if (!_settings.CurrentValue.CheckQmmUpdatesOnStartup)
        {
            _logger.LogInformation("Skipped the startup QMM update check: turned off in Settings");
        }
        else if (await _selfUpdate.RunAsync(cancellationToken))
        {
            _logger.LogInformation("QMM is restarting to update; the mod update check runs after the restart");
            return;
        }

        if (!_settings.CurrentValue.CheckModUpdatesOnStartup)
        {
            _logger.LogInformation("Skipped the startup mod update check: turned off in Settings");
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        await _modUpdates.CheckOnStartupAsync(cancellationToken);
    }
}