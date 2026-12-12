using System.Globalization;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdRunReporter" />: "Starting SteamCMD" when a run starts (or what the retry says), then each later
/// stage its lines show. Within a run the stage only moves forward, so a late line doesn't take the text back. With
/// more than one batch, every text names the batch's items. Created by <see cref="SteamCmdRunReporterFactory" />.
/// </summary>
public sealed class SteamCmdRunReporter : ISteamCmdRunReporter
{
    private readonly IProgress<string>? _progress;
    private readonly ISteamCmdOutputParser _parser;
    private readonly IReadOnlyList<ulong> _requested;
    private string _scope = string.Empty;
    private SteamCmdStageLine _current = new(SteamCmdStage.Starting);

    /// <summary>
    /// Creates the progress text of one download.
    /// </summary>
    /// <param name="progress">Where the texts go, or <see langword="null" /> to drop them.</param>
    /// <param name="parser">Reads the stage from SteamCMD's lines.</param>
    /// <param name="requested">All items asked for, in order.</param>
    public SteamCmdRunReporter(IProgress<string>? progress, ISteamCmdOutputParser parser, IReadOnlyList<ulong> requested)
    {
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(requested);
        _progress = progress;
        _parser = parser;
        _requested = requested;
    }

    /// <inheritdoc />
    public void StartBatch(int first, int last)
    {
        var items = string.Create(
            CultureInfo.InvariantCulture,
            $"Workshop items {first}–{last} of {_requested.Count}");
        _progress?.Report($"Downloading {items} with SteamCMD");
        _scope = $" ({items})";
    }

    /// <inheritdoc />
    public void StartRun() => StartRun(null);

    /// <inheritdoc />
    public void StartRetryRun(int count) => StartRun(string.Create(
        CultureInfo.InvariantCulture,
        $"Downloading {count} Workshop item(s) again with SteamCMD"));

    /// <inheritdoc />
    public void ReportBusyPause(int seconds, int attempt, int retries) => _progress?.Report(string.Create(
        CultureInfo.InvariantCulture,
        $"Steam is busy; trying again in {seconds} s (attempt {attempt} of {retries})"));

    /// <inheritdoc />
    public void StartBusyRetryRun(int count, int attempt, int retries) => StartRun(string.Create(
        CultureInfo.InvariantCulture,
        $"Downloading {count} Workshop item(s) again with SteamCMD (attempt {attempt} of {retries})"));

    /// <inheritdoc />
    public void OnLine(string line)
    {
        if (_progress is null || _parser.ParseStageLine(line) is not { } next || next.Stage < _current.Stage || next == _current)
        {
            return;
        }

        _current = next;
        _progress.Report(Text(next));
    }

    // A run starts: shown as startText (a retry says so), or as "Starting SteamCMD".
    private void StartRun(string? startText)
    {
        _current = new SteamCmdStageLine(SteamCmdStage.Starting);
        _progress?.Report(startText ?? Text(_current));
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