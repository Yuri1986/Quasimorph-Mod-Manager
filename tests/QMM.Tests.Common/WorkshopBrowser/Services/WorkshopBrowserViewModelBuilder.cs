using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Shell.Services;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Services;
using QMM.App.WorkshopBrowser.ViewModels;
using QMM.Core.Http.Services;
using QMM.Core.Operations.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Operations.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Threading.Services;
using QMM.Tests.Common.WorkshopRequirements.Services;

namespace QMM.Tests.Common.WorkshopBrowser.Services;

/// <summary>
/// Builds a <see cref="WorkshopBrowserViewModel" /> over the real URL rules and fakes for the web view, the engine
/// check, the queue, the guard, the system browser, the settings, the page script's file, the library and the dialogs.
/// The page script host, the Required items check and its offer are the real ones; pages read over HTTP are scripted.
/// </summary>
public sealed class WorkshopBrowserViewModelBuilder
{
    /// <summary>
    /// The missing-engine hint every built view model shows.
    /// </summary>
    public const string EngineHint = "Install the fake engine.";

    /// <summary>
    /// The web views the browser creates.
    /// </summary>
    public FakeWorkshopWebViewFactory WebViews { get; } = new();

    /// <summary>
    /// The engine check; an engine is installed unless a test says otherwise.
    /// </summary>
    public FixedWebViewEngineProbe Engine { get; } = new();

    /// <summary>
    /// The workflow behind "Add to queue". Records the inputs.
    /// </summary>
    public ScriptedAddToQueueWorkflow AddToQueue { get; } = new();

    /// <summary>
    /// The operation guard; proceeds unless a test says otherwise.
    /// </summary>
    public ScriptedOperationGuard Guard { get; } = new();

    /// <summary>
    /// The system browser that other sites open in.
    /// </summary>
    public RecordingShellLauncher Shell { get; } = new();

    /// <summary>
    /// The settings; the start page is the default hub unless a test sets it.
    /// </summary>
    public FakeSettingsMonitor Settings { get; } = new();

    /// <summary>
    /// The page script file; missing unless a test sets it.
    /// </summary>
    public FakeWorkshopScriptSource Script { get; } = new();

    /// <summary>
    /// The installed Workshop IDs.
    /// </summary>
    public FakeInstalledWorkshopItems Installed { get; } = new();

    /// <summary>
    /// The download queue (the badges' queued IDs, and "– Queued" removes from it).
    /// </summary>
    public FakeDownloadQueue Queue { get; } = new();

    /// <summary>
    /// The dialogs (the Required items question).
    /// </summary>
    public RecordingDialogService Dialogs { get; } = new();

    /// <summary>
    /// The required items read over HTTP; none unless a test says otherwise.
    /// </summary>
    public ScriptedWorkshopRequiredItemsResolver Requirements { get; } = new();

    /// <summary>
    /// The view model's logger.
    /// </summary>
    public ILogger<WorkshopBrowserViewModel> Logger { get; set; } = NullLogger<WorkshopBrowserViewModel>.Instance;

    /// <summary>
    /// The script runner's logger (scripts that didn't run, and failures of the work the page's events start).
    /// </summary>
    public ILogger<WorkshopScriptRunner> RunnerLogger { get; set; } = NullLogger<WorkshopScriptRunner>.Instance;

    /// <summary>
    /// The Add to queue runs; when <see langword="null" />, a real <see cref="WorkshopAddQueue" /> over this builder's
    /// fakes.
    /// </summary>
    public IWorkshopAddQueue? Adds { get; set; }

    /// <summary>
    /// The Adds of the view model built last, recorded so a test can wait for the ones the page's messages start.
    /// </summary>
    public RecordingWorkshopAddQueue? StartedAdds { get; private set; }

    /// <summary>
    /// Builds the view model.
    /// </summary>
    public WorkshopBrowserViewModel Build()
    {
        StartedAdds = new RecordingWorkshopAddQueue(Adds ?? new WorkshopAddQueue(
            Guard,
            AddToQueue,
            new RequiredItemsCheck(
                Requirements,
                new RequiredItemsOffer(Installed, Queue, Dialogs, AddToQueue),
                new OperationTracker(),
                NullLogger<RequiredItemsCheck>.Instance),
            Queue,
            NullLogger<WorkshopAddQueue>.Instance));
        var runner = new WorkshopScriptRunner(RunnerLogger);
        return new(
            WebViews,
            new WebViewEngineCheck(Engine, new WebViewEnginePlatform(EngineHint), NullLogger<WebViewEngineCheck>.Instance),
            new WorkshopPageClassifier(new WorkshopUrls(new QueryStringReader()), new QueryStringReader(), new QMM.Core.WorkshopApi.Models.WorkshopApiOptions()),
            new WorkshopNavigationPolicy(new WorkshopUrls(new QueryStringReader())),
            new WorkshopPageActions(
                new WorkshopPageMessageHandler(
                    new WorkshopPageMessageParser(new WorkshopUrls(new QueryStringReader())),
                    new WorkshopNavigationPolicy(new WorkshopUrls(new QueryStringReader())),
                    NullLogger<WorkshopPageMessageHandler>.Instance),
                StartedAdds,
                Queue,
                new PageOpener(Shell, Dialogs, NullLogger<PageOpener>.Instance),
                runner,
                NullLogger<WorkshopPageActions>.Instance),
            Settings,
            new WorkshopPageScriptHost(
                Script,
                new WorkshopPageStateScript(),
                Queue,
                Installed,
                new ImmediateUiDispatcher(),
                runner,
                NullLogger<WorkshopPageScriptHost>.Instance),
            new WorkshopAddresses(),
            runner,
            Logger);
    }
}