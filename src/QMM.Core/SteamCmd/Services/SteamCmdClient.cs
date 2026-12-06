using System.Globalization;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;
using QMM.Core.Time.Abstractions;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdClient" />: anonymous SteamCMD runs of at most <see cref="SteamCmdOptions.MaxItemsPerRun" />
/// items, each followed by one more run for the items that failed (a fresh SteamCMD fails its first download). The
/// English result lines are the main signal, and a downloaded item's folder is the path SteamCMD reported. An item
/// without any result line still counts as downloaded when its download folder was written during the run
/// (<see cref="ISteamCmdDownloadFolderProbe" />); otherwise it has failed.
/// </summary>
public sealed class SteamCmdClient : ISteamCmdClient
{
    /// <summary>
    /// The error of an item SteamCMD printed nothing for and didn't write.
    /// </summary>
    public const string NoResultReason = "SteamCMD reported no result for this item.";

    private readonly ISteamCmdProcess _steamCmd;
    private readonly ISteamCmdOutputParser _parser;
    private readonly ISteamCmdDownloadFolderProbe _folderProbe;
    private readonly IClock _clock;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly SteamCmdOptions _options;
    private readonly ILogger<SteamCmdClient> _logger;

    public SteamCmdClient(
        ISteamCmdProcess steamCmd,
        ISteamCmdOutputParser parser,
        ISteamCmdDownloadFolderProbe folderProbe,
        IClock clock,
        IOptionsMonitor<QmmSettings> settings,
        SteamCmdOptions options,
        ILogger<SteamCmdClient> logger)
    {
        ArgumentNullException.ThrowIfNull(steamCmd);
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(folderProbe);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _steamCmd = steamCmd;
        _parser = parser;
        _folderProbe = folderProbe;
        _clock = clock;
        _settings = settings;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SteamCmdDownloadResult> DownloadAsync(
        IEnumerable<ulong> ids,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);

        var requested = ids.Distinct().ToList();
        if (requested.Count == 0)
        {
            return new SteamCmdDownloadResult([], null);
        }

        var folder = _settings.CurrentValue.SteamCmdFolder;
        if (string.IsNullOrWhiteSpace(folder))
        {
            var notSet = new SteamCmdProblem("SteamCMD folder: not set");
            return new SteamCmdDownloadResult([.. requested.Select(id => new SteamCmdItemResult(id, null, notSet.Message))], notSet);
        }

        var results = new Dictionary<ulong, SteamCmdItemResult>();
        var wanted = requested.ToHashSet();
        void OnLine(string line)
        {
            if (_parser.ParseResultLine(line) is { } result && wanted.Contains(result.Id))
            {
                results[result.Id] = result;
            }
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Downloading {Count} Workshop item(s) with SteamCMD: {Ids}",
                requested.Count,
                string.Join(", ", requested));
        }

        var batches = requested.Chunk(Math.Max(1, _options.MaxItemsPerRun)).ToList();
        SteamCmdProblem? problem = null;
        var done = 0;
        foreach (var batch in batches)
        {
            if (batches.Count > 1)
            {
                progress?.Report(string.Create(
                    CultureInfo.InvariantCulture,
                    $"Downloading Workshop items {done + 1}–{done + batch.Length} of {requested.Count} with SteamCMD"));
            }

            problem = await DownloadBatchAsync(folder, batch, results, OnLine, cancellationToken).ConfigureAwait(false);
            done += batch.Length;
            if (problem is not null)
            {
                // SteamCMD itself is broken (it couldn't start, libraries are missing): later runs would fail the same way.
                break;
            }
        }

        var missingReason = problem?.FullText ?? NoResultReason;
        var items = requested
            .Select(id => results.TryGetValue(id, out var result) ? result : new SteamCmdItemResult(id, null, missingReason))
            .ToList();
        foreach (var item in items.Where(item => !item.IsSuccess))
        {
            _logger.LogWarning("Workshop item {Id} wasn't downloaded: {Reason}", item.Id, item.Error);
        }

        return new SteamCmdDownloadResult(items, problem);
    }

    // One run for the batch, then one more for its failed items. Returns SteamCMD's problem, if any.
    private async Task<SteamCmdProblem?> DownloadBatchAsync(
        string folder,
        ulong[] batch,
        Dictionary<ulong, SteamCmdItemResult> results,
        Action<string> onLine,
        CancellationToken cancellationToken)
    {
        var started = _clock.UtcNow;
        var run = await _steamCmd.RunAsync(folder, BuildArguments(batch), onLine, cancellationToken).ConfigureAwait(false);
        AcceptWrittenFolders(folder, batch, results, started);

        // A fresh SteamCMD fails its first Workshop download with "Failure" ("No workshop depot defined") until it has
        // fetched the app's info, which it does during that run. One more call for the failed items then succeeds.
        var retry = batch.Where(id => !results.TryGetValue(id, out var result) || !result.IsSuccess).ToList();
        if (run.Problem is null && retry.Count > 0)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Retrying {Count} Workshop item(s) once: {Ids}",
                    retry.Count,
                    string.Join(", ", retry));
            }

            started = _clock.UtcNow;
            run = await _steamCmd.RunAsync(folder, BuildArguments(retry), onLine, cancellationToken).ConfigureAwait(false);
            AcceptWrittenFolders(folder, retry, results, started);
        }

        return run.Problem;
    }

    // Items with no result line at all (lost output, a crash after writing) count as downloaded when SteamCMD wrote
    // their folder during this run. An explicit failure line always wins.
    private void AcceptWrittenFolders(
        string folder,
        IEnumerable<ulong> ids,
        Dictionary<ulong, SteamCmdItemResult> results,
        DateTimeOffset started)
    {
        foreach (var id in ids.Where(id => !results.ContainsKey(id)))
        {
            if (_folderProbe.FindDownloadedItem(folder, id, started) is { } path)
            {
                _logger.LogWarning(
                    "SteamCMD printed no result for Workshop item {Id}, but its download folder {Path} was written during the run; using it",
                    id,
                    path);
                results[id] = new SteamCmdItemResult(id, path, null);
            }
        }
    }

    private List<string> BuildArguments(IEnumerable<ulong> ids)
    {
        var appId = _options.AppId.ToString(CultureInfo.InvariantCulture);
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