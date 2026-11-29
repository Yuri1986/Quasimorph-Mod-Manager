using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.WorkshopBrowser.ViewModels;
using QMM.Core.WorkshopBrowser.Services;
using QMM.Tests.Common.Operations.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Common.WorkshopBrowser.Services;

/// <summary>
/// Builds a <see cref="WorkshopBrowserViewModel" /> over the real URL rules and fakes for the web view, the engine
/// check, the queue, the guard, the system browser and the settings.
/// </summary>
public sealed class WorkshopBrowserViewModelBuilder
{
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
    /// Builds the view model.
    /// </summary>
    public WorkshopBrowserViewModel Build() =>
        new(
            WebViews,
            Engine,
            new FixedWebViewEnginePlatform(),
            new WorkshopPageClassifier(),
            new WorkshopNavigationPolicy(),
            new WorkshopPageMessageParser(),
            AddToQueue,
            Guard,
            Shell,
            Settings,
            NullLogger<WorkshopBrowserViewModel>.Instance);
}