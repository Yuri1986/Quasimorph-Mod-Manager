using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.Library.Models;
using QMM.App.Operations.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Operations.Abstractions;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="ILibraryScanCoordinatorFactory" /> over the services a scan uses. Holds no state of its own.
/// </summary>
public sealed class LibraryScanCoordinatorFactory : ILibraryScanCoordinatorFactory
{
    private readonly ILibraryLoader _loader;
    private readonly IPlayerLogCheckWorkflow _playerLogCheck;
    private readonly IOperationGuard _guard;
    private readonly IOperationPreflight _preflight;
    private readonly IOperationTracker _tracker;
    private readonly IDialogService _dialogs;
    private readonly ILibraryRefreshRequests _refreshRequests;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<LibraryScanCoordinator> _logger;

    public LibraryScanCoordinatorFactory(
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
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(playerLogCheck);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(preflight);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(refreshRequests);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(logger);
        _loader = loader;
        _playerLogCheck = playerLogCheck;
        _guard = guard;
        _preflight = preflight;
        _tracker = tracker;
        _dialogs = dialogs;
        _refreshRequests = refreshRequests;
        _dispatcher = dispatcher;
        _logger = logger;
    }

    /// <inheritdoc />
    public ILibraryScanCoordinator Create(Action<LibraryScanResult> show) =>
        new LibraryScanCoordinator(
            show,
            _loader,
            _playerLogCheck,
            _guard,
            _preflight,
            _tracker,
            _dialogs,
            _refreshRequests,
            _dispatcher,
            _logger);
}