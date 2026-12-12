using Microsoft.Extensions.Logging;

using QMM.App.SelfUpdate.Abstractions;
using QMM.App.SelfUpdate.Models;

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
            // Velopack documents no exceptions for this, so any failure means the copy can't be inspected and is
            // treated as a manual copy. Logged at Warning: a manual copy normally answers false without throwing, so
            // a failure here is unexpected (review PA-D5).
            logger.LogWarning(exception, "Velopack couldn't inspect the running copy; treating it as a manual install");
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
    public async Task<VelopackUpdateCheck> CheckForUpdatesAsync(QmmUpdateChannel channel)
    {
        // Velopack answers null both for an empty channel and for nothing newer; only the source knows which.
        var source = _sources.Create(channel);
        var update = await new UpdateManager(source, options: null, locator: null).CheckForUpdatesAsync();
        return update is null && source is IChannelReleaseSource { FoundNoOfferedRelease: true }
            ? VelopackUpdateCheck.ChannelEmpty
            : VelopackUpdateCheck.Of(update);
    }

    /// <inheritdoc />
    public Task DownloadUpdatesAsync(UpdateInfo update, QmmUpdateChannel channel, Action<int> progress, CancellationToken cancellationToken) =>
        Create(channel).DownloadUpdatesAsync(update, progress, cancellationToken);

    /// <inheritdoc />
    public void ApplyOnExitAndRestart(VelopackAsset release) =>
        Create(QmmUpdateChannel.Stable).WaitExitThenApplyUpdates(release, silent: false, restart: true, restartArgs: null);

    private UpdateManager Create(QmmUpdateChannel channel) =>
        new(_sources.Create(channel), options: null, locator: null);
}