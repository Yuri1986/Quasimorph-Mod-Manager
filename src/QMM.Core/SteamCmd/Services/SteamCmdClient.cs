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
/// Each run reports its stage as progress text (starting, updating itself, connecting, downloading an item) from the
/// lines SteamCMD prints. SteamCMD buffers its output when it isn't writing to a console, so the lines often come in
/// bursts and late; a stage only ever moves forward within a run, so a late line doesn't take the text back.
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
    private readonly TimeProvider _time;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly SteamCmdOptions _options;
    private readonly ILogger<SteamCmdClient> _logger;

    public SteamCmdClient(
        ISteamCmdProcess steamCmd,
        ISteamCmdOutputParser parser,
        ISteamCmdDownloadFolderProbe folderProbe,
        TimeProvider time,
        IOptionsMonitor<QmmSettings> settings,
        SteamCmdOptions options,
        ILogger<SteamCmdClient> logger)
    {
        ArgumentNullException.ThrowIfNull(steamCmd);
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(folderProbe);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _steamCmd = steamCmd;
        _parser = parser;
        _folderProbe = folderProbe;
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
        SteamCmdProblem? problem = null;
        var done = 0;
        try
        {
            foreach (var batch in batches)
            {
                var scope = string.Empty;
                if (batches.Count > 1)
                {
                    var items = string.Create(
                        CultureInfo.InvariantCulture,
                        $"Workshop items {done + 1}–{done + batch.Length} of {requested.Count}");
                    progress?.Report($"Downloading {items} with SteamCMD");
                    scope = $" ({items})";
                }

                var reporter = new RunReporter(progress, _parser, requested, scope);

                problem = await DownloadBatchAsync(folder, batch, results, OnLine, reporter, cancellationToken).ConfigureAwait(false);
                problem ??= await RetryBusyItemsAsync(folder, batch, results, OnLine, busyRetries, reporter, cancellationToken)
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
                [.. requested.Select(results.GetValueOrDefault).OfType<SteamCmdItemResult>().Where(item => item.IsSuccess)],
                exception);
        }

        return Collect(requested, results, problem);
    }

    private static SteamCmdDownloadResult FolderNotSet(List<ulong> requested)
    {
        var notSet = new SteamCmdProblem("SteamCMD folder: not set");
        return new SteamCmdDownloadResult([.. requested.Select(id => new SteamCmdItemResult(id, null, notSet.Message))], notSet);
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
            .Select(id => results.TryGetValue(id, out var result) ? result : new SteamCmdItemResult(id, null, missingReason))
            .ToList();
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            foreach (var item in items.Where(item => !item.IsSuccess))
            {
                _logger.LogDebug("Workshop item {Id} wasn't downloaded: {Reason}", item.Id, item.Error);
            }
        }

        return new SteamCmdDownloadResult(items, problem);
    }

    // One run for the batch, then one more for its failed items. Returns SteamCMD's problem, if any.
    private async Task<SteamCmdProblem?> DownloadBatchAsync(
        string folder,
        ulong[] batch,
        Dictionary<ulong, SteamCmdItemResult> results,
        Action<string> onLine,
        RunReporter reporter,
        CancellationToken cancellationToken)
    {
        var started = _time.GetUtcNow();
        var run = await RunAsync(folder, batch, onLine, reporter, null, cancellationToken).ConfigureAwait(false);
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

            var again = string.Create(
                CultureInfo.InvariantCulture,
                $"Downloading {retry.Count} Workshop item(s) again with SteamCMD");
            started = _time.GetUtcNow();
            run = await RunAsync(folder, retry, onLine, reporter, again, cancellationToken).ConfigureAwait(false);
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
        RunReporter reporter,
        CancellationToken cancellationToken)
    {
        // A negative pause would make Task.Delay throw (or, at -1 ms, wait forever): it counts as none.
        var delay = _options.BusyRetryDelay < TimeSpan.Zero ? TimeSpan.Zero : _options.BusyRetryDelay;
        var seconds = (int)Math.Ceiling(delay.TotalSeconds);
        for (var attempt = 1; attempt <= retries; attempt++)
        {
            var busy = batch.Where(id => results.TryGetValue(id, out var result) && result.IsBusy).ToList();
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

            reporter.Report(string.Create(
                CultureInfo.InvariantCulture,
                $"Steam is busy; trying again in {seconds} s (attempt {attempt} of {retries})"));
            await Task.Delay(delay, _time, cancellationToken).ConfigureAwait(false);
            var again = string.Create(
                CultureInfo.InvariantCulture,
                $"Downloading {busy.Count} Workshop item(s) again with SteamCMD (attempt {attempt} of {retries})");

            // A run that prints nothing for an item leaves its "Busy" in place (so the folder fallback doesn't apply, as
            // for the run above): it counts as still busy.
            var run = await RunAsync(folder, busy, onLine, reporter, again, cancellationToken).ConfigureAwait(false);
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
                results[id] = new SteamCmdItemResult(id, path, null);
            }
        }
    }

    // One SteamCMD run for ids: its lines go to onLine (results) and to the reporter (the stage). The run is shown as
    // startText (a retry says so), or as "Starting SteamCMD".
    private Task<SteamCmdRunResult> RunAsync(
        string folder,
        IEnumerable<ulong> ids,
        Action<string> onLine,
        RunReporter reporter,
        string? startText,
        CancellationToken cancellationToken)
    {
        reporter.StartRun(startText);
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

    /// <summary>
    /// Turns one batch's runs into progress text: "Starting SteamCMD" when a run starts, then each later stage its
    /// lines show. Within a run the stage only moves forward. Lines arrive on SteamCMD's output thread, one at a time.
    /// </summary>
    private sealed class RunReporter
    {
        private readonly IProgress<string>? _progress;
        private readonly ISteamCmdOutputParser _parser;
        private readonly IReadOnlyList<ulong> _requested;
        private readonly string _scope;
        private SteamCmdStageLine _current = new(SteamCmdStage.Starting);

        public RunReporter(IProgress<string>? progress, ISteamCmdOutputParser parser, IReadOnlyList<ulong> requested, string scope)
        {
            _progress = progress;
            _parser = parser;
            _requested = requested;
            _scope = scope;
        }

        public void Report(string text) => _progress?.Report(text);

        public void StartRun(string? startText)
        {
            _current = new SteamCmdStageLine(SteamCmdStage.Starting);
            _progress?.Report(startText ?? Text(_current));
        }

        public void OnLine(string line)
        {
            if (_progress is null || _parser.ParseStageLine(line) is not { } next || next.Stage < _current.Stage || next == _current)
            {
                return;
            }

            _current = next;
            _progress.Report(Text(next));
        }

        private string Text(SteamCmdStageLine stage) => stage.Stage switch
        {
            SteamCmdStage.Updating when stage.Percent is { } percent => string.Create(
                CultureInfo.InvariantCulture,
                $"SteamCMD is updating itself: {percent} %{_scope}"),
            SteamCmdStage.Updating => $"SteamCMD is updating itself{_scope}",
            SteamCmdStage.Connecting => $"SteamCMD is connecting to Steam{_scope}",
            SteamCmdStage.Downloading => DownloadingText(stage.ItemId),
            _ => $"Starting SteamCMD{_scope}",
        };

        // "SteamCMD is downloading Workshop item 123 (2 of 5)": the position among all items asked for.
        private string DownloadingText(ulong? id)
        {
            var position = id is { } item ? IndexOf(item) + 1 : 0;
            return _requested.Count > 1 && position > 0
                ? string.Create(
                    CultureInfo.InvariantCulture,
                    $"SteamCMD is downloading Workshop item {id} ({position} of {_requested.Count})")
                : string.Create(CultureInfo.InvariantCulture, $"SteamCMD is downloading Workshop item {id}");
        }

        private int IndexOf(ulong id)
        {
            for (var i = 0; i < _requested.Count; i++)
            {
                if (_requested[i] == id)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}