using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.ModUpdates.ViewModels;
using QMM.App.Setup.Abstractions;
using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Services;
using QMM.Tests.Common.ModUpdates.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Startup.WhenRunningStartupSequence;

public class ForSteps
{
    private readonly List<string> _steps = [];
    private readonly IFirstRunCheck _firstRun = Substitute.For<IFirstRunCheck>();
    private readonly IStartupSelfUpdateCheck _selfUpdate = Substitute.For<IStartupSelfUpdateCheck>();
    private readonly RecordingModUpdateWorkflow _workflow = new();
    private readonly FakeSettingsMonitor _settings = new();
    private readonly StartupSequence _sequence;

    public ForSteps()
    {
        _settings.CurrentValue.CheckQmmUpdatesOnStartup = true;
        _settings.CurrentValue.CheckModUpdatesOnStartup = true;
        _firstRun.RunAsync().Returns(_ =>
        {
            _steps.Add("settings");
            return Task.CompletedTask;
        });
        _selfUpdate.RunAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            _steps.Add("self-update");
            return false;
        });
        _sequence = new StartupSequence(
            _firstRun,
            _selfUpdate,
            new ModUpdatesViewModel(_workflow, new ImmediateUiDispatcher()),
            _settings,
            NullLogger<StartupSequence>.Instance);
    }

    [Test]
    public async Task TheSettingsCheck_ThenTheSelfUpdate_ThenTheModCheck()
    {
        await _sequence.RunAsync();

        await Assert.That(_steps).IsEquivalentTo(["settings", "self-update"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(_workflow.Calls).IsEquivalentTo(["CheckOnStartup"]);
    }

    [Test]
    public async Task BothChecksCanBeTurnedOff()
    {
        _settings.CurrentValue.CheckQmmUpdatesOnStartup = false;
        _settings.CurrentValue.CheckModUpdatesOnStartup = false;

        await _sequence.RunAsync();

        await Assert.That(_steps).IsEquivalentTo(["settings"]);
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
    public async Task AcceptanceTestTwenty_ARefusedSelfUpdate_GoesOnToTheModCheck()
    {
        _selfUpdate.RunAsync(Arg.Any<CancellationToken>()).Returns(false);

        await _sequence.RunAsync();

        await Assert.That(_workflow.Calls).IsEquivalentTo(["CheckOnStartup"]);
    }

    [Test]
    public async Task ThePlaceholderSelfUpdate_NeverRestarts()
    {
        await Assert.That(await new NoStartupSelfUpdateCheck().RunAsync()).IsFalse();
    }
}