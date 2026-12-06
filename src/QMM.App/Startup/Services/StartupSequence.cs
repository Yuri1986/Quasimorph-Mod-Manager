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
public sealed class StartupSequence(
    IInstallerEntryVersionSync installerEntry,
    IDesktopIntegration desktopIntegration,
    IFirstRunCheck firstRun,
    IUpdatedToNotice updatedTo,
    IStartupSelfUpdateCheck selfUpdate,
    ModUpdatesViewModel modUpdates,
    IOptionsMonitor<QmmSettings> settings,
    ILogger<StartupSequence> logger) : IStartupSequence
{
    /// <inheritdoc />
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        installerEntry.Sync();
        await desktopIntegration.RefreshAsync(cancellationToken);
        await firstRun.RunAsync();
        await updatedTo.ShowAsync();

        if (!settings.CurrentValue.CheckQmmUpdatesOnStartup)
        {
            logger.LogInformation("Skipped the startup QMM update check: turned off in Settings");
        }
        else if (await selfUpdate.RunAsync(cancellationToken))
        {
            logger.LogInformation("QMM is restarting to update; the mod update check runs after the restart");
            return;
        }

        if (!settings.CurrentValue.CheckModUpdatesOnStartup)
        {
            logger.LogInformation("Skipped the startup mod update check: turned off in Settings");
            return;
        }

        await modUpdates.CheckOnStartupAsync(cancellationToken);
    }
}