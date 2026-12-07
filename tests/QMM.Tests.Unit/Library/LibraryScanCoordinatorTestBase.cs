using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.Library.Models;
using QMM.App.Library.Services;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Library;

/// <summary>
/// A library scan coordinator over a scripted loader (each scan runs until the test ends it) and a dispatcher that
/// queues posted work. Records the results it hands over and its <c>IsScanning</c> changes.
/// </summary>
public abstract class LibraryScanCoordinatorTestBase
{
    /// <summary>
    /// How long a requester may take to return once released. Generous: it only ends a test that would otherwise hang.
    /// </summary>
    protected static readonly TimeSpan FailAfter = TimeSpan.FromSeconds(30);

    protected LibraryScanCoordinatorTestBase()
    {
        Coordinator = new LibraryScanCoordinator(
            Results.Add,
            Loader,
            Builder.BuildPlayerLogCheck(),
            Builder.Guard,
            Builder.Preflight,
            new OperationTracker(),
            Builder.Dialogs,
            Builder.RefreshRequests,
            Dispatcher,
            Logger);
        Coordinator.IsScanningChanged += (_, _) => ScanningChanges.Add(Coordinator.IsScanning);
    }

    /// <summary>
    /// The guard, preflight, dialogs, refresh requests and Player.log the coordinator uses.
    /// </summary>
    protected MainWindowViewModelBuilder Builder { get; } = new();

    protected ScriptedLibraryLoader Loader { get; } = new();

    protected QueuedUiDispatcher Dispatcher { get; } = new();

    protected FakeLogger<LibraryScanCoordinator> Logger { get; } = new();

    protected LibraryScanCoordinator Coordinator { get; }

    /// <summary>
    /// The results handed to the library, oldest first.
    /// </summary>
    protected List<LibraryScanResult> Results { get; } = [];

    /// <summary>
    /// <c>IsScanning</c> after each <c>IsScanningChanged</c>.
    /// </summary>
    protected List<bool> ScanningChanges { get; } = [];

    [After(Test)]
    public void DisposeCoordinator() => Coordinator.Dispose();

    protected int ErrorLogCount => Logger.Collector.GetSnapshot().Count(record => record.Level == LogLevel.Error);

    protected static LibrarySnapshot Snapshot(string folder) =>
        LibraryFixture.Snapshot([new LibraryFixture().Mod(folder, folder)]);

    protected string ShownFolders() =>
        string.Join(",", Results.Select(result => string.Join("+", result.Snapshot.Mods.Select(mod => mod.Folder))));

    /// <summary>
    /// Waits for a requester that should have been released (its continuation runs asynchronously); fails with a
    /// <see cref="TimeoutException" /> instead of hanging when it never is.
    /// </summary>
    protected static Task Released(Task requester) => requester.WaitAsync(FailAfter);
}