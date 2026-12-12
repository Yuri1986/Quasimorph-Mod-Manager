using QMM.Core.Operations.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Runs the library's scans one at a time: the startup scan, Refresh, rescans after a removal, the scans that updates
/// and syncs ask for (<see cref="ILibraryRefreshRequests" />), and Clean up mod list, which runs like a scan. A scan
/// requested while another scan or Clean up runs isn't dropped: every request during one run shares one more scan after
/// it, and each caller returns once that scan finished. Each scan's result goes to the library that created the
/// coordinator. Use it on the UI thread; everything it hands back arrives there.
/// </summary>
public interface ILibraryScanCoordinator : IDisposable
{
    /// <summary>
    /// Raised on the UI thread when <see cref="IsScanning" /> changes.
    /// </summary>
    event EventHandler? IsScanningChanged;

    /// <summary>
    /// Whether a scan or Clean up runs, including the scans requested meanwhile.
    /// </summary>
    bool IsScanning { get; }

    /// <summary>
    /// The startup scan. Skipped silently when the Scan operation's settings are invalid, because the setup banner
    /// already says why.
    /// </summary>
    Task LoadOnStartupAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Refresh: scans through the operation guard (the Scan operation).
    /// </summary>
    Task RefreshAsync();

    /// <summary>
    /// Scans once the operation guard lets <paramref name="operation" /> start (staging an edit while the load order
    /// isn't known: the Enable/disable operation); otherwise the guard has said what is missing and nothing is scanned.
    /// </summary>
    Task ScanThroughGuardAsync(Operation operation);

    /// <summary>
    /// Scans without asking the guard (the caller's own operation already passed it). An error is logged and shown;
    /// only <see cref="OperationCanceledException" /> is thrown.
    /// </summary>
    Task ScanAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs <paramref name="work" /> (Clean up mod list) like a scan: with <see cref="IsScanning" /> set, and followed by
    /// the scans requested meanwhile. A scan or run in progress is waited for first, so they never overlap. Neither this
    /// nor <see cref="ScanAsync" /> may be called from inside <paramref name="work" />: that call would wait for the run
    /// it is part of, which never ends.
    /// </summary>
    Task RunExclusiveAsync(Func<Task> work);
}