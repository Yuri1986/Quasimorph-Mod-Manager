using System.Runtime.CompilerServices;

using Microsoft.Extensions.Logging;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Models;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Models;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Models;

namespace QMM.Core.Workshop.Services;

/// <summary>
/// <see cref="IWorkshopItemsInstaller" /> on <see cref="ISteamCmdClient" />, <see cref="IWorkshopModSourceFactory" />
/// and <see cref="IModInstaller" />. SteamCMD's copy of an item is deleted after a cancelled or failed install too.
/// </summary>
public sealed class WorkshopItemsInstaller : IWorkshopItemsInstaller
{
    /// <summary>
    /// The error recorded when SteamCMD gave no reason.
    /// </summary>
    public const string NoDownloadReason = "SteamCMD didn't download it.";

    private readonly ISteamCmdClient _steamCmd;
    private readonly IWorkshopModSourceFactory _sources;
    private readonly IModInstaller _installer;
    private readonly ILogger<WorkshopItemsInstaller> _logger;

    public WorkshopItemsInstaller(
        ISteamCmdClient steamCmd,
        IWorkshopModSourceFactory sources,
        IModInstaller installer,
        ILogger<WorkshopItemsInstaller> logger)
    {
        ArgumentNullException.ThrowIfNull(steamCmd);
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(installer);
        ArgumentNullException.ThrowIfNull(logger);
        _steamCmd = steamCmd;
        _sources = sources;
        _installer = installer;
        _logger = logger;
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<WorkshopInstallOutcome> InstallAsync(
        IReadOnlyList<WorkshopInstallRequest> requests,
        IProgress<string>? progress = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requests);
        if (requests.Count == 0)
        {
            yield break;
        }

        progress?.Report($"Downloading {requests.Count} Workshop items with SteamCMD");
        var pending = new Queue<WorkshopInstallRequest>(requests);
        var results = new Dictionary<ulong, SteamCmdItemResult>();
        try
        {
            SteamCmdDownloadResult download;
            try
            {
                download = await _steamCmd.DownloadAsync(requests.Select(request => request.Id), progress, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SteamCmdDownloadCancelledException exception)
            {
                // Cancelled between SteamCMD runs, or during one: the items already downloaded were never installed,
                // so the finally deletes their copies.
                foreach (var item in exception.Downloaded)
                {
                    results[item.Id] = item;
                }

                throw;
            }

            foreach (var item in download.Items)
            {
                results.Add(item.Id, item);
            }

            while (pending.TryDequeue(out var request))
            {
                var title = request.Details?.Title is { Length: > 0 } fresh ? fresh : request.Title;
                var item = results.GetValueOrDefault(request.Id);
                if (item is not SteamCmdItemDownloaded downloaded)
                {
                    // An item SteamCMD's result left out failed with SteamCMD's problem, if any.
                    yield return Failed(
                        request,
                        title,
                        item is SteamCmdItemFailed failed ? failed.Error : download.Problem?.FullText ?? NoDownloadReason);
                    continue;
                }

                progress?.Report($"Installing {title}");
                yield return await InstallOneAsync(request, title, downloaded.Path, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            // A cancelled download or run (or a caller that stops early) leaves the items it never reached: delete
            // their copies.
            await CleanUpNotInstalledAsync(pending, results).ConfigureAwait(false);
        }
    }

    private async Task<WorkshopInstallOutcome> InstallOneAsync(
        WorkshopInstallRequest request,
        string title,
        string path,
        CancellationToken cancellationToken)
    {
        var source = _sources.Create(request.Id, path, request.Details);
        var installed = false;
        try
        {
            var result = await _installer.InstallAsync(source, cancellationToken).ConfigureAwait(false);
            if (result.Status == ModInstallStatus.Installed)
            {
                installed = true;
                return new WorkshopInstallOutcome(request.Id, title, InstallOutcomeStatus.Installed, null, result.Warnings);
            }

            return new WorkshopInstallOutcome(request.Id, title, InstallOutcomeStatus.Cancelled, null, []);
        }
        catch (ModInstallException exception)
        {
            _logger.LogError(exception, "Couldn't install Workshop item {WorkshopId}", request.Id);
            return new WorkshopInstallOutcome(request.Id, title, InstallOutcomeStatus.Failed, exception.Message, []);
        }
        finally
        {
            // Not installed (cancelled, failed, or an error the installer didn't expect, which the caller sees): the
            // copy goes.
            if (!installed)
            {
                await CleanUpAsync(source).ConfigureAwait(false);
            }
        }
    }

    private async Task CleanUpNotInstalledAsync(
        IEnumerable<WorkshopInstallRequest> requests,
        Dictionary<ulong, SteamCmdItemResult> results)
    {
        foreach (var request in requests)
        {
            if (results.GetValueOrDefault(request.Id) is SteamCmdItemDownloaded downloaded)
            {
                await CleanUpAsync(_sources.Create(request.Id, downloaded.Path, request.Details)).ConfigureAwait(false);
            }
        }
    }

    private WorkshopInstallOutcome Failed(WorkshopInstallRequest request, string title, string error)
    {
        _logger.LogWarning("Workshop item {WorkshopId} failed: {Error}", request.Id, error);
        return new WorkshopInstallOutcome(request.Id, title, InstallOutcomeStatus.Failed, error, []);
    }

    private async Task CleanUpAsync(IModSource source)
    {
        try
        {
            await source.CleanUpAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't delete the downloaded copy in {SourceFolder}", source.SourceFolder);
        }
    }
}