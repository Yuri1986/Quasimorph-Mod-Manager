using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.Library.Models;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Threading.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Models;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="ILibraryScanCoordinator" /> over the library loader and the quiet Player.log read. Created by
/// <see cref="LibraryScanCoordinatorFactory" /> for the one library, which owns and disposes it. It keeps state (the
/// pending scan, <see cref="IsScanning" />) and listens to <see cref="ILibraryRefreshRequests" /> until disposed.
/// </summary>
public sealed class LibraryScanCoordinator : ILibraryScanCoordinator
{
    private readonly Action<LibraryScanResult> _show;
    private readonly ILibraryLoader _loader;
    private readonly IPlayerLogCheckWorkflow _playerLogCheck;
    private readonly IOperationGuard _guard;
    private readonly IOperationPreflight _preflight;
    private readonly IOperationTracker _tracker;
    private readonly IDialogService _dialogs;
    private readonly ILibraryRefreshRequests _refreshRequests;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<LibraryScanCoordinator> _logger;
    private TaskCompletionSource? _pendingScan;

    // Ends when the run in progress (work and the scans requested meanwhile) is done; null while none runs.
    private TaskCompletionSource? _running;
    private bool _disposed;

    public LibraryScanCoordinator(
        Action<LibraryScanResult> show,
        ILibraryLoader loader,
        IPlayerLogCheckWorkflow playerLogCheck,
        IOperationGuard guard,
        IOperationPreflight preflight,
        IOperationTracker tracker,
        IDialogService dialogs,
        ILibraryRefreshRequests refreshRequests,
        IUiDispatcher dispatcher,
        ILogger<LibraryScanCoordinator> logger)
    {
        ArgumentNullException.ThrowIfNull(show);
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(playerLogCheck);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(preflight);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(refreshRequests);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(logger);
        _show = show;
        _loader = loader;
        _playerLogCheck = playerLogCheck;
        _guard = guard;
        _preflight = preflight;
        _tracker = tracker;
        _dialogs = dialogs;
        _refreshRequests = refreshRequests;
        _dispatcher = dispatcher;
        _logger = logger;
        _refreshRequests.Requested += OnRefreshRequested;
    }

    /// <inheritdoc />
    public event EventHandler? IsScanningChanged;

    /// <inheritdoc />
    public bool IsScanning
    {
        get;
        private set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            IsScanningChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public async Task LoadOnStartupAsync(CancellationToken cancellationToken = default)
    {
        var check = await _preflight.CheckAsync(Operation.Scan, cancellationToken);
        if (!check.CanStart)
        {
            _logger.LogInformation("Skipped the startup scan: the mods folder settings are invalid");
            return;
        }

        await ScanAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task RefreshAsync() => ScanThroughGuardAsync(Operation.Scan);

    /// <inheritdoc />
    public async Task ScanThroughGuardAsync(Operation operation)
    {
        if (await _guard.EnsureAsync(operation) == GuardDecision.Proceed)
        {
            await ScanAsync(CancellationToken.None);
        }
    }

    // A scan requested while another scan or Clean up runs waits for one more scan after it: several requests during
    // one run share that scan, and each caller returns once it has finished, so it sees the fresh library.
    /// <inheritdoc />
    public async Task ScanAsync(CancellationToken cancellationToken = default)
    {
        if (IsScanning)
        {
            _pendingScan ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await _pendingScan.Task;
            return;
        }

        await RunExclusiveAsync(() => ScanOnceAsync(cancellationToken));
    }

    // Runs work (a scan or Clean up) with IsScanning set, then the scans requested meanwhile, until none is pending. A
    // run in progress is waited for first, so two never overlap.
    /// <inheritdoc />
    public async Task RunExclusiveAsync(Func<Task> work)
    {
        ArgumentNullException.ThrowIfNull(work);

        while (_running is { } running)
        {
            await running.Task;
        }

        var run = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _running = run;
        IsScanning = true;
        try
        {
            await work();
        }
        finally
        {
            try
            {
                while (_pendingScan is { } pending)
                {
                    _pendingScan = null;
                    try
                    {
                        await ScanOnceAsync(CancellationToken.None);
                    }
                    finally
                    {
                        pending.TrySetResult();
                    }
                }
            }
            finally
            {
                IsScanning = false;

                // Only when a follow-up scan threw: its newer requesters don't wait forever.
                _pendingScan?.TrySetResult();
                _pendingScan = null;
                _running = null;
                run.TrySetResult();
            }
        }
    }

    /// <summary>
    /// Stops listening to the refresh requests.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _refreshRequests.Requested -= OnRefreshRequested;
    }

    // An update or sync changed the mods folder; its operation already passed the guard.
    private void OnRefreshRequested(object? sender, EventArgs e) =>
        _dispatcher.Post(() => _ = ScanAsync(CancellationToken.None));

    private async Task ScanOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            LibrarySnapshot snapshot;
            PlayerLogReport? loadFailures;
            using (_tracker.Begin("Scanning mods"))
            {
                snapshot = await _loader.LoadAsync(cancellationToken);
                loadFailures = await _playerLogCheck.ReadQuietlyAsync(cancellationToken);
            }

            _show(new LibraryScanResult(snapshot, loadFailures));
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Scanned the mods folder: {ModCount} mods, {ProblemCount} problems",
                    snapshot.Mods.Count,
                    snapshot.Problems.Count);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Couldn't scan the mods folder");
            await _dialogs.ShowErrorAsync("Can't scan the mods folder", exception.Message);
        }
    }
}