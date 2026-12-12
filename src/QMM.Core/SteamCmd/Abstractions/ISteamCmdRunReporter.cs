namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// The progress text of one download's SteamCMD runs: which batch, which run (the first, the one retry, a retry after
/// "Busy"), the pause before a busy retry, and the stage each run's lines show. Within a run the stage only moves
/// forward. One per download, created by <see cref="ISteamCmdRunReporterFactory" />, because it remembers the batch and
/// the stage it reported last.
/// </summary>
public interface ISteamCmdRunReporter
{
    /// <summary>
    /// A new batch of the items asked for, at positions <paramref name="first" /> to <paramref name="last" /> (counted
    /// from 1). Reports the batch, and later texts name it. Not called when all items fit in one batch.
    /// </summary>
    void StartBatch(int first, int last);

    /// <summary>
    /// The first run of a batch starts: "Starting SteamCMD".
    /// </summary>
    void StartRun();

    /// <summary>
    /// The one retry run for <paramref name="count" /> failed items starts.
    /// </summary>
    void StartRetryRun(int count);

    /// <summary>
    /// The pause of <paramref name="seconds" /> before busy retry <paramref name="attempt" /> of
    /// <paramref name="retries" /> starts.
    /// </summary>
    void ReportBusyPause(int seconds, int attempt, int retries);

    /// <summary>
    /// Busy retry run <paramref name="attempt" /> of <paramref name="retries" />, for <paramref name="count" /> items,
    /// starts.
    /// </summary>
    void StartBusyRetryRun(int count, int attempt, int retries);

    /// <summary>
    /// One line SteamCMD printed during the current run. Lines arrive on SteamCMD's output thread, one at a time.
    /// </summary>
    void OnLine(string line);
}