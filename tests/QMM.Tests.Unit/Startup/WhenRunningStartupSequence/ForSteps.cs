using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using QMM.App.ModUpdates.ViewModels;
using QMM.App.SelfUpdate.Abstractions;
using QMM.App.Setup.Abstractions;
using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Services;
using QMM.App.Threading.Services;
using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.Installer.Abstractions;
using QMM.Tests.Common.ModUpdates.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Startup.WhenRunningStartupSequence;

public class ForSteps
{
    private readonly List<string> _steps = [];
    private readonly IInstallerEntryVersionSync _installerEntry = Substitute.For<IInstallerEntryVersionSync>();
    private readonly IDesktopIntegration _desktopIntegration = Substitute.For<IDesktopIntegration>();
    private readonly IFirstRunCheck _firstRun = Substitute.For<IFirstRunCheck>();
    private readonly IUpdatedToNotice _updatedTo = Substitute.For<IUpdatedToNotice>();
    private readonly IStartupSelfUpdateCheck _selfUpdate = Substitute.For<IStartupSelfUpdateCheck>();
    private readonly RecordingModUpdateWorkflow _workflow = new();
    private readonly FakeSettingsMonitor _settings = new();
    private readonly StartupSequence _sequence;

    public ForSteps()
    {
        _settings.CurrentValue.CheckQmmUpdatesOnStartup = true;
        _settings.CurrentValue.CheckModUpdatesOnStartup = true;
        _installerEntry.When(entry => entry.Sync()).Do(_ => _steps.Add("installer-entry"));
        _desktopIntegration.RefreshAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            _steps.Add("desktop-entries");
            return Task.CompletedTask;
        });
        _firstRun.RunAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            _steps.Add("settings");
            return Task.CompletedTask;
        });
        _updatedTo.ShowAsync().Returns(_ =>
        {
            _steps.Add("updated-to");
            return Task.CompletedTask;
        });
        _selfUpdate.RunAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            _steps.Add("self-update");
            return false;
        });
        _sequence = new StartupSequence(
            _installerEntry,
            _desktopIntegration,
            _firstRun,
            _updatedTo,
            _selfUpdate,
            new ModUpdatesViewModel(_workflow, new RecordingModPinWorkflow(), new ImmediateUiDispatcher(), new ElapsedProgressFactory(new FakeTimeProvider()), NullLogger<ModUpdatesViewModel>.Instance),
            _settings,
            NullLogger<StartupSequence>.Instance);
    }

    [Test]
    public async Task TheInstallerEntry_ThenTheSettingsCheck_ThenTheSelfUpdate_ThenTheModCheck()
    {
        // Also acceptance test 20: the self-update is refused (the stub returns false), and the mod check follows.
        await _sequence.RunAsync();

        await Assert.That(_steps).IsEquivalentTo(["installer-entry", "desktop-entries", "settings", "updated-to", "self-update"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(_workflow.Calls).IsEquivalentTo(["CheckOnStartup"]);
    }

    [Test]
    public async Task BothChecksCanBeTurnedOff()
    {
        _settings.CurrentValue.CheckQmmUpdatesOnStartup = false;
        _settings.CurrentValue.CheckModUpdatesOnStartup = false;

        await _sequence.RunAsync();

        await Assert.That(_steps).IsEquivalentTo(["installer-entry", "desktop-entries", "settings", "updated-to"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(_workflow.Calls).IsEmpty();
    }

    [Test]
    public async Task AnAcceptedSelfUpdate_LeavesTheModCheckForAfterTheRestart()
    {
        _selfUpdate.RunAsync(Arg.Any<CancellationToken>()).Returns(true);

        await _sequence.RunAsync();

        await Assert.That(_workflow.Calls).IsEmpty();
    }

    [Test]
    public async Task AfterExit_NothingNewStarts()
    {
        using var exiting = new CancellationTokenSource();
        await exiting.CancelAsync();

        await Assert.That(() => _sequence.RunAsync(exiting.Token)).Throws<OperationCanceledException>();

        await Assert.That(_steps).IsEmpty();
        await Assert.That(_workflow.Calls).IsEmpty();
    }

    [Test]
    public async Task TheFirstRunCheck_GetsTheStartupToken()
    {
        // Review PA-A1: the scan and sync offer after a startup wizard stop when QMM exits.
        using var exiting = new CancellationTokenSource();

        await _sequence.RunAsync(exiting.Token);

        await _firstRun.Received(1).RunAsync(exiting.Token);
    }

    [Test]
    public async Task AnExitDuringTheFirstRunCheck_StopsTheStagesAfterIt()
    {
        using var exiting = new CancellationTokenSource();
        _firstRun.RunAsync(Arg.Any<CancellationToken>()).Returns(async _ =>
        {
            _steps.Add("settings");
            await exiting.CancelAsync();
        });
        _steps.Clear();

        await Assert.That(() => _sequence.RunAsync(exiting.Token)).Throws<OperationCanceledException>();

        await Assert.That(_steps).IsEquivalentTo(["installer-entry", "desktop-entries", "settings"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(_workflow.Calls).IsEmpty();
    }
}