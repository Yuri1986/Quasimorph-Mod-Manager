using Microsoft.Extensions.Logging;

using QMM.App.SelfUpdate.Abstractions;
using QMM.Core;
using QMM.Core.GitHub.Abstractions;

using Velopack;
using Velopack.Sources;

namespace QMM.App.SelfUpdate.Services;

/// <summary>
/// <see cref="IVelopackUpdateManager" /> on a new <see cref="UpdateManager" /> per call, so a changed pre-release setting
/// or GitHub token counts at once. The channel is the RID stored in the installed copy, so none is passed. Register it
/// as a singleton: <see cref="IsInstalled" /> is computed once.
/// </summary>
public sealed class VelopackUpdateManager : IVelopackUpdateManager
{
    private const string RepositoryUrl = "https://github.com/" + ProductInfo.UpdateRepository;

    private readonly IGitHubTokenStore _token;

    /// <summary>
    /// Asks Velopack once whether it installed the running copy.
    /// </summary>
    public VelopackUpdateManager(IGitHubTokenStore token, ILogger<VelopackUpdateManager> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _token = token;
        try
        {
            IsInstalled = Create(includePrereleases: false).IsInstalled;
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
    public async Task<UpdateInfo?> CheckForUpdatesAsync(bool includePrereleases) =>
        await Create(includePrereleases).CheckForUpdatesAsync();

    /// <inheritdoc />
    public Task DownloadUpdatesAsync(UpdateInfo update, bool includePrereleases, Action<int> progress, CancellationToken cancellationToken) =>
        Create(includePrereleases).DownloadUpdatesAsync(update, progress, cancellationToken);

    /// <inheritdoc />
    public void ApplyOnExitAndRestart(VelopackAsset release) =>
        Create(includePrereleases: false).WaitExitThenApplyUpdates(release, silent: false, restart: true, restartArgs: null);

    private UpdateManager Create(bool includePrereleases) =>
        new(new GithubSource(RepositoryUrl, _token.Get(), includePrereleases, downloader: null), options: null, locator: null);
}