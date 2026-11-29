using System.Globalization;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdClient" />: one anonymous SteamCMD call for the whole batch, then one more call for the items
/// that failed (a fresh SteamCMD fails its first download). Only the English result lines count; an item without one
/// has failed, and a downloaded item's folder is the path SteamCMD reported.
/// </summary>
public sealed class SteamCmdClient(
    ISteamCmdProcess steamCmd,
    ISteamCmdOutputParser parser,
    IOptionsMonitor<QmmSettings> settings,
    SteamCmdOptions options,
    ILogger<SteamCmdClient> logger) : ISteamCmdClient
{
    /// <inheritdoc />
    public async Task<SteamCmdDownloadResult> DownloadAsync(IEnumerable<ulong> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);

        var requested = ids.Distinct().ToList();
        if (requested.Count == 0)
        {
            return new SteamCmdDownloadResult([], null);
        }

        var folder = settings.CurrentValue.SteamCmdFolder;
        if (string.IsNullOrWhiteSpace(folder))
        {
            var notSet = new SteamCmdProblem("SteamCMD folder: not set");
            return new SteamCmdDownloadResult([.. requested.Select(id => new SteamCmdItemResult(id, null, notSet.Message))], notSet);
        }

        var results = new Dictionary<ulong, SteamCmdItemResult>();
        var wanted = requested.ToHashSet();
        void OnLine(string line)
        {
            if (parser.ParseResultLine(line) is { } result && wanted.Contains(result.Id))
            {
                results[result.Id] = result;
            }
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "Downloading {Count} Workshop item(s) with SteamCMD: {Ids}",
                requested.Count,
                string.Join(", ", requested));
        }

        var run = await steamCmd.RunAsync(folder, BuildArguments(requested), OnLine, cancellationToken)
            .ConfigureAwait(false);

        // A fresh SteamCMD fails its first Workshop download with "Failure" ("No workshop depot defined") until it has
        // fetched the app's info, which it does during that run. One more call for the failed items then succeeds.
        var retry = requested.Where(id => !results.TryGetValue(id, out var result) || !result.IsSuccess).ToList();
        if (run.Problem is null && retry.Count > 0)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation(
                    "Retrying {Count} Workshop item(s) once: {Ids}",
                    retry.Count,
                    string.Join(", ", retry));
            }

            run = await steamCmd.RunAsync(folder, BuildArguments(retry), OnLine, cancellationToken)
                .ConfigureAwait(false);
        }

        var missingReason = run.Problem?.FullText ?? "SteamCMD reported no result for this item.";
        var items = requested
            .Select(id => results.TryGetValue(id, out var result) ? result : new SteamCmdItemResult(id, null, missingReason))
            .ToList();
        foreach (var item in items.Where(item => !item.IsSuccess))
        {
            logger.LogWarning("Workshop item {Id} wasn't downloaded: {Reason}", item.Id, item.Error);
        }

        return new SteamCmdDownloadResult(items, run.Problem);
    }

    private List<string> BuildArguments(IEnumerable<ulong> ids)
    {
        var appId = options.AppId.ToString(CultureInfo.InvariantCulture);
        var arguments = new List<string> { "+login", "anonymous" };
        foreach (var id in ids)
        {
            arguments.Add("+workshop_download_item");
            arguments.Add(appId);
            arguments.Add(id.ToString(CultureInfo.InvariantCulture));
        }

        arguments.Add("+quit");
        return arguments;
    }
}