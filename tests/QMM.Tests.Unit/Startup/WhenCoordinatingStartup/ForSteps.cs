using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.App.Installation.Abstractions;
using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Models;
using QMM.App.Startup.Services;

namespace QMM.Tests.Unit.Startup.WhenCoordinatingStartup;

public class ForSteps
{
    private readonly List<string> _ran = [];
    private readonly FakeLogger<StartupCoordinator> _logger = new();

    private IStartupStep Step(string name, bool afterWizard = false, Exception? failure = null)
    {
        var step = Substitute.For<IStartupStep>();
        step.Name.Returns(name);
        step.RunsAfterFirstRunWizard.Returns(afterWizard);
        step.RunAsync(Arg.Any<CancellationToken>()).Returns(async _ =>
        {
            // Each step really waits, so a step that started before the previous one finished would show up out of order.
            await Task.Yield();
            _ran.Add(name);
            if (failure is not null)
            {
                throw failure;
            }
        });
        return step;
    }

    [Test]
    public async Task EveryStepRuns_InTheOrderGiven_EachAfterThePrevious()
    {
        var coordinator = new StartupCoordinator([Step("clean-up"), Step("library"), Step("lists"), Step("queue"), Step("sequence")], _logger);

        await coordinator.RunAsync();

        await Assert.That(_ran).IsEquivalentTo(["clean-up", "library", "lists", "queue", "sequence"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task AFailingStep_IsLoggedAsAnError_AndTheNextStepStillRuns()
    {
        var failure = new InvalidOperationException("boom");
        var coordinator = new StartupCoordinator([Step("library", failure: failure), Step("sequence")], _logger);

        await coordinator.RunAsync();

        await Assert.That(_ran).IsEquivalentTo(["library", "sequence"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        var error = _logger.Collector.GetSnapshot().Single(record => record.Level == LogLevel.Error);
        await Assert.That(error.Exception).IsSameReferenceAs(failure);
        await Assert.That(error.Message).IsEqualTo("The startup step library failed");
    }

    [Test]
    public async Task AStepThatThrowsBeforeItsFirstAwait_DoesNotEscape()
    {
        var throwing = Substitute.For<IStartupStep>();
        throwing.Name.Returns("broken");
        throwing.RunAsync(Arg.Any<CancellationToken>()).Returns<Task>(_ => throw new InvalidOperationException("sync"));
        var coordinator = new StartupCoordinator([throwing, Step("sequence")], _logger);

        await coordinator.RunAsync();

        await Assert.That(_ran).IsEquivalentTo(["sequence"]);
        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Error);
    }

    [Test]
    public async Task AfterTheWizard_OnlyTheStepsThatAskForItRun()
    {
        var coordinator = new StartupCoordinator([Step("clean-up"), Step("library", afterWizard: true), Step("sequence")], _logger);

        await coordinator.RunAfterFirstRunWizardAsync();

        await Assert.That(_ran).IsEquivalentTo(["library"]);
    }

    [Test]
    public async Task ACancelledStart_StopsWithoutAnError()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var coordinator = new StartupCoordinator([Step("library"), Step("sequence")], _logger);

        await coordinator.RunAsync(cancellation.Token);

        await Assert.That(_ran).IsEmpty();
        await Assert.That(_logger.Collector.GetSnapshot().Any(record => record.Level >= LogLevel.Error)).IsFalse();
    }

    [Test]
    public async Task TheStartupSequenceStep_IsSkippedWhenQmmExitsAfterStartup()
    {
        var sequence = Substitute.For<IStartupSequence>();
        var step = new StartupSequenceStep(
            sequence,
            StartupOptions.Default with { ExitAfterStartup = true },
            new FakeLogger<StartupSequenceStep>());

        await step.RunAsync();

        await sequence.DidNotReceiveWithAnyArgs().RunAsync(default);
    }

    [Test]
    public async Task TheStartupSequenceStep_RunsTheSequenceOtherwise()
    {
        var sequence = Substitute.For<IStartupSequence>();
        var step = new StartupSequenceStep(sequence, StartupOptions.Default, new FakeLogger<StartupSequenceStep>());

        await step.RunAsync();

        await sequence.ReceivedWithAnyArgs(1).RunAsync(default);
    }

    [Test]
    public async Task TheInstallCleanUpStep_PassesItsFailureOnToTheCoordinator()
    {
        var cleanup = Substitute.For<IStartupInstallCleanup>();
        cleanup.RunAsync(Arg.Any<CancellationToken>()).Returns<Task>(_ => throw new InvalidOperationException("broken"));
        var coordinator = new StartupCoordinator([new InstallCleanupStartupStep(cleanup), Step("library")], _logger);

        await coordinator.RunAsync();

        await cleanup.ReceivedWithAnyArgs(1).RunAsync(default);
        await Assert.That(_ran).IsEquivalentTo(["library"]);
        await Assert.That(_logger.Collector.GetSnapshot().Single(record => record.Level == LogLevel.Error).Message)
            .IsEqualTo("The startup step install clean-up failed");
    }
}