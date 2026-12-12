using System.Collections.Specialized;
using System.ComponentModel;
using System.IO.Abstractions;

using Avalonia.Threading;

using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using QMM.App.Library.ViewModels;
using QMM.App.Queue.Abstractions;
using QMM.App.Queue.Services;
using QMM.App.Queue.ViewModels;
using QMM.App.Settings.Models;
using QMM.App.Settings.ViewModels;
using QMM.App.Shell.Services;
using QMM.App.Threading.Abstractions;
using QMM.App.Threading.Services;
using QMM.Core.AppData.Models;
using QMM.Core.AppData.Services;
using QMM.Core.GitHub.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.UI.Threading.WhenCoreCompletesOnAPoolThread;

/// <summary>
/// Core awaits with <c>ConfigureAwait(false)</c> (ADR 0016), so its events, progress reports and callbacks can arrive
/// on a pool thread. On a real dispatcher, the view models must still change on the UI thread only.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldUpdateViewModelsOnTheUiThread
{
    private readonly HeadlessSession _session;

    public ShouldUpdateViewModelsOnTheUiThread(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task WhenTheDownloadQueueChanges()
    {
        var (changedOnUiThread, entries, changes) = await _session.Dispatch(async () =>
        {
            var fileSystem = new FakeFileSystem();
            var root = fileSystem.Path.Combine(fileSystem.Path.GetTempPath(), "qmm-threading");
            var paths = new AppDataPaths(fileSystem, new AppDataOptions(fileSystem.Path.Combine(root, "app-data")), new FixedAppDataLocation(root), new PathContainment(new FileSystem(), new FixedAppDataLocation(root)));
            using var queue = new DownloadQueue(
                new PoolThreadJsonFileStore<QueueDocument>(new JsonFileStore<QueueDocument>(fileSystem, new FakeClock(), new AtomicFileWriter(fileSystem), new FreePathFinder(fileSystem), [], NullLogger<JsonFileStore<QueueDocument>>.Instance)),
                paths,
                NullLogger<DownloadQueue>.Instance);
            bool? raisedOnUiThread = null;
            queue.Changed += (_, _) => raisedOnUiThread = Dispatcher.UIThread.CheckAccess();
            var builder = new MainWindowViewModelBuilder { Dispatcher = new AvaloniaUiDispatcher() };
            using var viewModel = BuildQueue(builder, queue, builder.DownloadQueue);
            var recorder = new ThreadRecorder();
            viewModel.Entries.CollectionChanged += recorder.OnCollectionChanged;
            viewModel.PropertyChanged += recorder.OnPropertyChanged;

            await queue.AddAsync([new QueueEntry(new WorkshopModSource(3348894966), "Double Backpack Size", null, FakeClock.DefaultStart, null)]);
            await PumpUntilAsync(() => viewModel.Entries.Count == 1);

            return (raisedOnUiThread, viewModel.Entries.Count, recorder);
        });

        await Assert.That(changedOnUiThread).IsFalse();
        await Assert.That(entries).IsEqualTo(1);
        await Assert.That(changes.Count).IsGreaterThan(0);
        await Assert.That(changes.OffUiThread).IsEqualTo(0);
    }

    [Test]
    public async Task WhenALibraryRefreshIsRequested()
    {
        var (mods, changes) = await _session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder { Dispatcher = new AvaloniaUiDispatcher() };
            builder.LibraryLoader.Snapshot = new LibraryFixture().ExistingInstall();
            using var library = builder.BuildLibrary();
            var recorder = new ThreadRecorder();
            library.ModsChanged += recorder.OnCollectionChanged;
            library.PropertyChanged += recorder.OnPropertyChanged;

            await Task.Run(builder.RefreshRequests.Request);
            await PumpUntilAsync(() => library.Mods.Count > 0 && !library.IsScanning);

            return (library.Mods.Count, recorder);
        });

        await Assert.That(mods).IsGreaterThan(0);
        await Assert.That(changes.Count).IsGreaterThan(0);
        await Assert.That(changes.OffUiThread).IsEqualTo(0);
    }

    [Test]
    public async Task WhenProgressIsReported()
    {
        var (reportedOnUiThread, steps, changes) = await _session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder { Dispatcher = new AvaloniaUiDispatcher() };
            var workflow = new PoolThreadDownloadWorkflow();
            using var viewModel = BuildQueue(builder, builder.Queue, workflow);
            var recorder = new ThreadRecorder();
            var shown = new List<string>();
            viewModel.PropertyChanged += recorder.OnPropertyChanged;
            viewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(DownloadQueueViewModel.Progress) && viewModel.Progress is { } progress)
                {
                    shown.Add(progress);
                }
            };

            await viewModel.DownloadCommand.ExecuteAsync(null);
            await PumpUntilAsync(() => shown.Count > 0);

            return (workflow.ReportedOnUiThread, shown, recorder);
        });

        await Assert.That(reportedOnUiThread).IsFalse();
        await Assert.That(steps).Contains(PoolThreadDownloadWorkflow.Step);
        await Assert.That(changes.OffUiThread).IsEqualTo(0);
    }

    [Test]
    public async Task WhenTheSettingsAreSaved()
    {
        // The save's read-modify-write (SettingsStore) goes through this store; the startup read of the settings file
        // (SettingsFileReader) builds its own store without a logger and already runs on the pool, and the reload
        // after a save uses the saved content, so neither needs it.
        PoolThreadJsonFileStore<SettingsFile>? poolStore = null;
        using var fixture = new SettingsFormFixture
        {
            ConfigureServices = services => services.AddSingleton<IJsonFileStore<SettingsFile>>(provider =>
                poolStore = new PoolThreadJsonFileStore<SettingsFile>(ActivatorUtilities.CreateInstance<JsonFileStore<SettingsFile>>(provider))),
        };
        var (notifiedOnUiThread, result, retention, onUiThreadAfterSave, changes) = await _session.Dispatch(async () =>
        {
            var monitor = fixture.Services.GetRequiredService<IOptionsMonitor<QmmSettings>>();
            bool? notified = null;
            using var subscription = monitor.OnChange(_ => notified = Dispatcher.UIThread.CheckAccess());
            var window = fixture.CreateSettingsWindow();
            var editor = (TextSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LogRetentionDays);
            var recorder = new ThreadRecorder();
            window.PropertyChanged += recorder.OnPropertyChanged;
            editor.PropertyChanged += recorder.OnPropertyChanged;

            editor.Text = "30";
            await ((IAsyncRelayCommand)window.SaveCommand).ExecuteAsync(null);
            var afterSave = Dispatcher.UIThread.CheckAccess();

            return (notified, window.Result, monitor.CurrentValue.LogRetentionDays, afterSave, recorder);
        });

        await Assert.That(poolStore).IsNotNull();
        await Assert.That(poolStore!.Loads).IsGreaterThan(0);
        await Assert.That(poolStore.Saves).IsGreaterThan(0);
        await Assert.That(notifiedOnUiThread).IsFalse();
        await Assert.That(result).IsEqualTo(SettingsWindowResult.Saved);
        await Assert.That(retention).IsEqualTo(30);
        await Assert.That(onUiThreadAfterSave).IsTrue();
        await Assert.That(changes.Count).IsGreaterThan(0);
        await Assert.That(changes.OffUiThread).IsEqualTo(0);
    }

    private static DownloadQueueViewModel BuildQueue(
        MainWindowViewModelBuilder builder,
        Core.Queue.Abstractions.IDownloadQueue queue,
        IDownloadQueueWorkflow workflow)
    {
        var dispatcher = builder.Dispatcher;
        var library = builder.BuildLibrary();
        return new DownloadQueueViewModel(
            queue,
            builder.AddToQueue,
            workflow,
            new QueueStatusResolver(new ModVersionComparer(), builder.QueueActivity),
            library,
            library,
            builder.Browser,
            new StatusNotes(dispatcher),
            dispatcher,
            new PageOpener(builder.Shell, builder.Dialogs, NullLogger<PageOpener>.Instance),
            new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()),
            builder.UpdateStrip,
            builder.RequiredItems);
    }

    // Runs the UI thread's queued work until done() holds, waiting a little between rounds for pool threads.
    private static async Task PumpUntilAsync(Func<bool> done)
    {
        for (var round = 0; round < 500 && !done(); round++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }

        Dispatcher.UIThread.RunJobs();
    }

    // Counts the view model changes and how many of them happened off the UI thread.
    private sealed class ThreadRecorder
    {
        private int _count;
        private int _offUiThread;

        public int Count => Volatile.Read(ref _count);

        public int OffUiThread => Volatile.Read(ref _offUiThread);

        public void OnPropertyChanged(object? sender, PropertyChangedEventArgs e) => Record();

        public void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => Record();

        private void Record()
        {
            Interlocked.Increment(ref _count);
            if (!Dispatcher.UIThread.CheckAccess())
            {
                Interlocked.Increment(ref _offUiThread);
            }
        }
    }

    // A download run whose progress arrives on a pool thread, as the Core queue runner reports it, and which completes
    // there.
    private sealed class PoolThreadDownloadWorkflow : IDownloadQueueWorkflow
    {
        public const string Step = "Downloading 1 of 1";

        public bool? ReportedOnUiThread { get; private set; }

        public async Task<QueueRunResult?> RunAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
        {
            await Task.Run(
                    () =>
                    {
                        ReportedOnUiThread = Dispatcher.UIThread.CheckAccess();
                        progress?.Report(Step);
                    },
                    cancellationToken)
                .ConfigureAwait(false);
            return QueueRunResult.Empty;
        }
    }
}