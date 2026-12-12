using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Dialogs.Services;
using QMM.App.Library.Services;
using QMM.App.ModUpdates.Abstractions;
using QMM.App.ModUpdates.Services;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.Shell.Services;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Operations.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Operations.Services;
using QMM.Tests.Common.Threading.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenRunningUpdateCommands;

/// <summary>
/// The real workflow over a scripted checker, updater and prompt, recording dialogs and real status notes.
/// </summary>
public abstract class WorkflowTestBase
{
    protected static readonly DateTimeOffset Baseline = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    protected WorkflowTestBase()
    {
        Notes = new StatusNotes(new ImmediateUiDispatcher());
        RefreshRequests.Requested += (_, _) => RefreshCount++;
        var tracker = new OperationTracker();
        Workflow = new ModUpdateWorkflow(
            Guard,
            Preflight,
            Loader,
            new ModUpdateCheck(tracker, Loader, Checker, Statuses, Dialogs, Notes, NullLogger<ModUpdateCheck>.Instance),
            new ModUpdateRun(tracker, Updater, Strip, new BatchResultReporter(Dialogs), RefreshRequests),
            Prompt,
            Dialogs,
            NullLogger<ModUpdateWorkflow>.Instance);
        Checker.CheckAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<CancellationToken>())
            .Returns(_ => CheckResult);
        Updater.UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<IProgress<string>?>(), Arg.Any<IProgress<ModUpdateItemProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(call => new ModUpdateResult([.. call.Arg<IReadOnlyList<InstalledMod>>().Select(mod => mod.Folder)], [], [], []));
        Prompt.ChooseAsync(Arg.Any<IReadOnlyList<ModUpdateCandidate>>()).Returns([]);
    }

    protected LibraryFixture Fixture { get; } = new();

    protected ScriptedOperationGuard Guard { get; } = new();

    protected ScriptedOperationPreflight Preflight { get; } = new();

    protected FakeLibraryLoader Loader { get; } = new();

    protected IModUpdateChecker Checker { get; } = Substitute.For<IModUpdateChecker>();

    protected ModUpdateStatusCache Statuses { get; } = new(new FixedAppDataLocation(Path.GetTempPath()));

    protected IModUpdater Updater { get; } = Substitute.For<IModUpdater>();

    protected UpdateStripViewModel Strip { get; } = new(new ImmediateUiDispatcher());

    protected IModUpdatePrompt Prompt { get; } = Substitute.For<IModUpdatePrompt>();

    protected RecordingDialogService Dialogs { get; } = new();

    protected StatusNotes Notes { get; }

    protected LibraryRefreshRequests RefreshRequests { get; } = new();

    protected int RefreshCount { get; private set; }

    protected ModUpdateWorkflow Workflow { get; }

    protected ModUpdateCheckResult CheckResult { get; set; } = ModUpdateCheckResult.Empty;

    protected InstalledMod WorkshopMod(ulong id, DateTimeOffset? baseline, bool pinned = false)
    {
        var folder = $"{id} Mod";
        var source = new WorkshopModSource(id, pinned);
        return Fixture.Mod(folder, $"Mod{id}", source, state: new ModStateEntry(folder, folder, $"Mod{id}", source, baseline, FakeClock.DefaultStart));
    }

    protected static ModUpdateCandidate Outdated(InstalledMod mod) =>
        new(mod, mod.Folder, new RemoteModVersion(RemoteModVersionKind.Available, Baseline.AddDays(2)));

    protected static ModUpdateCheckResult Found(params ModUpdateCandidate[] updates) =>
        new(
            updates,
            updates.ToDictionary(update => update.Mod.Folder, update => update.Remote, StringComparer.OrdinalIgnoreCase),
            [],
            updates.Select(update => update.Mod.Folder).ToHashSet(StringComparer.OrdinalIgnoreCase));

    protected static ModUpdateCheckResult Failed(string error) =>
        new([], new Dictionary<string, RemoteModVersion>(), [error], new HashSet<string>());
}