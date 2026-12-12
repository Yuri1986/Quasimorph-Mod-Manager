using System.Globalization;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdClient" />: anonymous SteamCMD runs of at most <see cref="SteamCmdOptions.MaxItemsPerRun" />
/// items, each followed by one more run for the items that failed (a fresh SteamCMD fails its first download), and then
/// by up to <see cref="QmmSettings.SteamCmdBusyRetries" /> runs, each after <see cref="SteamCmdOptions.BusyRetryDelay" />,
/// for the items Steam still answered with "Busy". The English result lines are the main signal, and a downloaded
/// item's folder is the path SteamCMD reported. An item without any result line still counts as downloaded when its
/// download folder was written during the run (<see cref="ISteamCmdDownloadFolderProbe" />); otherwise it has failed.
/// Each batch and run, and the stage each run's lines show, are reported as progress text by an
/// <see cref="ISteamCmdRunReporter" /> (one per download).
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
    private readonly ISteamCmdRunReporterFactory _reporters;
    private readonly TimeProvider _time;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly SteamCmdOptions _options;
    private readonly ILogger<SteamCmdClient> _logger;

    public SteamCmdClient(
        ISteamCmdProcess steamCmd,
        ISteamCmdOutputParser parser,
        ISteamCmdDownloadFolderProbe folderProbe,
        ISteamCmdRunReporterFactory reporters,
        TimeProvider time,
        IOptionsMonitor<QmmSettings> settings,
        SteamCmdOptions options,
        ILogger<SteamCmdClient> logger)
    {
        ArgumentNullException.ThrowIfNull(steamCmd);
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(folderProbe);
        ArgumentNullException.ThrowIfNull(reporters);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _steamCmd = steamCmd;
        _parser = parser;
        _folderProbe = folderProbe;
        _reporters = reporters;
        _time = time;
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

        var settings = _settings.CurrentValue;
        var folder = settings.SteamCmdFolder;
        if (string.IsNullOrWhiteSpace(folder))
        {
            return FolderNotSet(requested);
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

        // Read once, so every batch uses the same value.
        var busyRetries = BusyRetries(settings);
        var batches = requested.Chunk(Math.Max(1, _options.MaxItemsPerRun)).ToList();
        var reporter = _reporters.Create(progress, requested);
        SteamCmdProblem? problem = null;
        var done = 0;
        try
        {
            foreach (var batch in batches)
            {
                if (batches.Count > 1)
                {
                    reporter.StartBatch(done + 1, done + batch.Length);
                }

                problem = await RunBatchAsync(folder, batch, results, OnLine, busyRetries, reporter, cancellationToken)
                    .ConfigureAwait(false);

                done += batch.Length;
                if (problem is not null)
                {
                    // SteamCMD itself is broken (it couldn't start, libraries are missing): later runs would fail the same way.
                    break;
                }
            }
        }
        catch (OperationCanceledException exception) when (exception is not SteamCmdDownloadCancelledException)
        {
            // The items downloaded before the cancel stay in SteamCMD's folder: the caller deletes their copies.
            throw new SteamCmdDownloadCancelledException(
                [.. requested.Select(results.GetValueOrDefault).OfType<SteamCmdItemDownloaded>()],
                exception);
        }

        return Collect(requested, results, problem);
    }

    private static SteamCmdDownloadResult FolderNotSet(List<ulong> requested)
    {
        var notSet = new SteamCmdProblem("SteamCMD folder: not set");
        return new SteamCmdDownloadResult([.. requested.Select(id => new SteamCmdItemFailed(id, notSet.Message))], notSet);
    }

    // An invalid value (the validator shows it) is kept in range.
    private static int BusyRetries(QmmSettings settings) => Math.Clamp(
        settings.SteamCmdBusyRetries,
        SteamCmdOptions.MinimumBusyRetries,
        SteamCmdOptions.MaximumBusyRetries);

    // One result per requested item, in the order asked; an item SteamCMD said nothing about gets SteamCMD's problem
    // or the generic reason. Each failure is logged at Debug only: the Workshop items installer, which turns it into the
    // item's failed outcome, logs it as a warning.
    private SteamCmdDownloadResult Collect(
        List<ulong> requested,
        Dictionary<ulong, SteamCmdItemResult> results,
        SteamCmdProblem? problem)
    {
        var missingReason = problem?.FullText ?? NoResultReason;
        var items = requested
            .Select(id => results.TryGetValue(id, out var result) ? result : new SteamCmdItemFailed(id, missingReason))
            .ToList();
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            foreach (var item in items.OfType<SteamCmdItemFailed>())
            {
                _logger.LogDebug("Workshop item {Id} wasn't downloaded: {Reason}", item.Id, item.Error);
            }
        }

        return new SteamCmdDownloadResult(items, problem);
    }

    // One batch: its runs (the first, the one retry, the busy retries). Returns SteamCMD's problem, if any.
    private async Task<SteamCmdProblem?> RunBatchAsync(
        string folder,
        ulong[] batch,
        Dictionary<ulong, SteamCmdItemResult> results,
        Action<string> onLine,
        int busyRetries,
        ISteamCmdRunReporter reporter,
        CancellationToken cancellationToken)
    {
        var problem = await DownloadBatchAsync(folder, batch, results, onLine, reporter, cancellationToken).ConfigureAwait(false);
        problem ??= await RetryBusyItemsAsync(folder, batch, results, onLine, busyRetries, reporter, cancellationToken)
            .ConfigureAwait(false);
        return problem;
    }

    // One run for the batch, then one more for its failed items. Returns SteamCMD's problem, if any.
    private async Task<SteamCmdProblem?> DownloadBatchAsync(
        string folder,
        ulong[] batch,
        Dictionary<ulong, SteamCmdItemResult> results,
        Action<string> onLine,
        ISteamCmdRunReporter reporter,
        CancellationToken cancellationToken)
    {
        var started = _time.GetUtcNow();
        reporter.StartRun();
        var run = await RunAsync(folder, batch, onLine, reporter, cancellationToken).ConfigureAwait(false);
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

            started = _time.GetUtcNow();
            reporter.StartRetryRun(retry.Count);
            run = await RunAsync(folder, retry, onLine, reporter, cancellationToken).ConfigureAwait(false);
            AcceptWrittenFolders(folder, retry, results, started);
        }

        return run.Problem;
    }

    // Steam's "Busy" is temporary, but an immediate second run (the one above) often hits it again. The items still busy
    // are downloaded again after a pause, up to the configured number of times. Returns SteamCMD's problem, if any.
    private async Task<SteamCmdProblem?> RetryBusyItemsAsync(
        string folder,
        ulong[] batch,
        Dictionary<ulong, SteamCmdItemResult> results,
        Action<string> onLine,
        int retries,
        ISteamCmdRunReporter reporter,
        CancellationToken cancellationToken)
    {
        // A negative pause would make Task.Delay throw (or, at -1 ms, wait forever): it counts as none.
        var delay = _options.BusyRetryDelay < TimeSpan.Zero ? TimeSpan.Zero : _options.BusyRetryDelay;
        var seconds = (int)Math.Ceiling(delay.TotalSeconds);
        for (var attempt = 1; attempt <= retries; attempt++)
        {
            var busy = batch.Where(id => results.TryGetValue(id, out var result) && result is SteamCmdItemFailed { IsBusy: true }).ToList();
            if (busy.Count == 0)
            {
                return null;
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Steam was busy with Workshop item(s) {Ids}; trying again in {Seconds} s (attempt {Attempt} of {Retries})",
                    string.Join(", ", busy),
                    seconds,
                    attempt,
                    retries);
            }

            reporter.ReportBusyPause(seconds, attempt, retries);
            await Task.Delay(delay, _time, cancellationToken).ConfigureAwait(false);

            // A run that prints nothing for an item leaves its "Busy" in place (so the folder fallback doesn't apply, as
            // for the run above): it counts as still busy.
            reporter.StartBusyRetryRun(busy.Count, attempt, retries);
            var run = await RunAsync(folder, busy, onLine, reporter, cancellationToken).ConfigureAwait(false);
            if (run.Problem is not null)
            {
                return run.Problem;
            }
        }

        return null;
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
                results[id] = new SteamCmdItemDownloaded(id, path);
            }
        }
    }

    // One SteamCMD run for ids, which the reporter has just shown as started: its lines go to onLine (results) and to
    // the reporter (the stage).
    private Task<SteamCmdRunResult> RunAsync(
        string folder,
        IEnumerable<ulong> ids,
        Action<string> onLine,
        ISteamCmdRunReporter reporter,
        CancellationToken cancellationToken)
    {
        return _steamCmd.RunAsync(
            folder,
            BuildArguments(ids),
            line =>
            {
                onLine(line);
                reporter.OnLine(line);
            },
            cancellationToken);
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