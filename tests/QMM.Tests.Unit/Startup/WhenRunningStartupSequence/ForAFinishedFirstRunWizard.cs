using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using QMM.App.ModUpdates.ViewModels;
using QMM.App.SelfUpdate.Abstractions;
using QMM.App.Setup.Services;
using QMM.App.Setup.ViewModels;
using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Services;
using QMM.App.Threading.Services;
using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.Installer.Abstractions;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.ModUpdates.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Threading.Services;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.Startup.WhenRunningStartupSequence;

/// <summary>
/// After a finished first-run wizard the library scans the mods folder; the update checks that follow in the startup
/// sequence start only once that scan has finished, so the folder is never scanned twice at once.
/// </summary>
public sealed class ForAFinishedFirstRunWizard : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();
    private readonly List<string> _steps = [];
    private readonly TaskCompletionSource _scan = new();
    private readonly TaskCompletionSource _scanStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly RecordingModUpdateWorkflow _workflow = new();
    private readonly ModUpdatesViewModel _modUpdates;
    private readonly StartupSequence _sequence;

    public ForAFinishedFirstRunWizard()
    {
        _fixture.Dialogs.Answer(true);
        _modUpdates = new ModUpdatesViewModel(_workflow, new RecordingModPinWorkflow(), new ImmediateUiDispatcher(), new ElapsedProgressFactory(new FakeTimeProvider()), NullLogger<ModUpdatesViewModel>.Instance);

        var library = Substitute.For<IStartupStep>();
        library.Name.Returns("library scan");
        library.RunsAfterFirstRunWizard.Returns(true);
        library.RunAsync(Arg.Any<CancellationToken>()).Returns(async _ =>
        {
            _steps.Add("scan started");
            _scanStarted.SetResult();
            await _scan.Task;
            _steps.Add("scan finished");
        });

        var preflight = Substitute.For<IOperationPreflight>();
        preflight.CheckRequiredSettings().Returns([]);
        var settingsFile = Substitute.For<ISettingsFileReader>();
        settingsFile.LastResult.Returns(new SettingsFileReadResult(new SettingsFile(), SettingsFileStatus.Missing, null));
        var opener = new FirstRunWizardOpener(
            () => _fixture.Services.GetRequiredService<FirstRunWizardViewModel>(),
            _fixture.Dialogs,
            _fixture.Appearance,
            new FirstRunWizardFollowUp(
                () => new StartupCoordinator([library], NullLogger<StartupCoordinator>.Instance),
                () => _modUpdates,
                NullLogger<FirstRunWizardFollowUp>.Instance),
            new ExclusiveGate(),
            NullLogger<FirstRunWizardOpener>.Instance);

        var selfUpdate = Substitute.For<IStartupSelfUpdateCheck>();
        selfUpdate.RunAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            _steps.Add("self-update check");
            return false;
        });
        var settings = new FakeSettingsMonitor();
        settings.CurrentValue.CheckQmmUpdatesOnStartup = true;
        settings.CurrentValue.CheckModUpdatesOnStartup = true;

        _sequence = new StartupSequence(
            Substitute.For<IInstallerEntryVersionSync>(),
            Substitute.For<IDesktopIntegration>(),
            new FirstRunCheck(preflight, settingsFile, opener, NullLogger<FirstRunCheck>.Instance),
            Substitute.For<IUpdatedToNotice>(),
            selfUpdate,
            _modUpdates,
            settings,
            NullLogger<StartupSequence>.Instance);
    }

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task TheUpdateChecksStart_OnlyAfterThePostWizardScanFinished()
    {
        var running = _sequence.RunAsync();
        await _scanStarted.Task;
        await Assert.That(_steps).IsEquivalentTo(["scan started"]);
        await Assert.That(_workflow.Calls).IsEmpty();

        _scan.SetResult();
        await running;

        await Assert.That(_steps)
            .IsEquivalentTo(["scan started", "scan finished", "self-update check"], CollectionOrdering.Matching);
        await Assert.That(_workflow.Calls)
            .IsEquivalentTo(["OfferSyncAfterSetup", "CheckOnStartup"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task IssueOneThirtySix_TheOfferToSyncFoundMods_ComesAfterTheScan_AndBeforeTheUpdateChecks()
    {
        _workflow.Gate = new TaskCompletionSource();
        var running = _sequence.RunAsync();
        await _scanStarted.Task;
        _scan.SetResult();

        // The offer (and a sync it starts) is still running: the self-update check waits for it.
        await Assert.That(_workflow.Calls).IsEquivalentTo(["OfferSyncAfterSetup"]);
        await Assert.That(_steps).DoesNotContain("self-update check");

        _workflow.Gate.SetResult();
        await running;

        await Assert.That(_steps).Contains("self-update check");
    }
}