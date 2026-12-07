using Microsoft.Extensions.Logging;

using QMM.App.SelfUpdate.Abstractions;

using QMM.Core.Settings.Models;

using Velopack;

namespace QMM.App.SelfUpdate.Services;

/// <summary>
/// <see cref="IVelopackUpdateManager" /> on a new <see cref="UpdateManager" /> per call, over the source
/// <see cref="IVelopackUpdateSourceFactory" /> chooses, so a changed update channel or GitHub token counts at once. The channel is the RID stored in the installed copy, so none is passed. Register it
/// as a singleton: <see cref="IsInstalled" /> is computed once.
/// </summary>
public sealed class VelopackUpdateManager : IVelopackUpdateManager
{
    private readonly IVelopackUpdateSourceFactory _sources;

    /// <summary>
    /// Asks Velopack once whether it installed the running copy.
    /// </summary>
    public VelopackUpdateManager(IVelopackUpdateSourceFactory sources, ILogger<VelopackUpdateManager> logger)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(logger);
        _sources = sources;
        try
        {
            IsInstalled = Create(QmmUpdateChannel.Stable).IsInstalled;
        }
        catch (Exception exception)
        {
            // A copy Velopack didn't install may not even have the files Velopack looks for; it is a manual copy.
            logger.LogDebug(exception, "Velopack couldn't inspect the running copy; treating it as a manual install");
            IsInstalled = false;
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("QMM install kind: {Kind}", IsInstalled ? "Velopack" : "manual (notify only)");
        }
    }

    /// <inheritdoc />
    public bool IsInstalled { get; }

    /// <inheritdoc />
    public Task<UpdateInfo?> CheckForUpdatesAsync(QmmUpdateChannel channel) =>
        Create(channel).CheckForUpdatesAsync();

    /// <inheritdoc />
    public Task DownloadUpdatesAsync(UpdateInfo update, QmmUpdateChannel channel, Action<int> progress, CancellationToken cancellationToken) =>
        Create(channel).DownloadUpdatesAsync(update, progress, cancellationToken);

    /// <inheritdoc />
    public void ApplyOnExitAndRestart(VelopackAsset release) =>
        Create(QmmUpdateChannel.Stable).WaitExitThenApplyUpdates(release, silent: false, restart: true, restartArgs: null);

    private UpdateManager Create(QmmUpdateChannel channel) =>
        new(_sources.Create(channel), options: null, locator: null);
}