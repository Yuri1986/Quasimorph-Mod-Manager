using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.App.Installation.Abstractions;
using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Services;

namespace QMM.Tests.Unit.Startup.WhenCoordinatingStartup;

public class ForInstallCleanUpStep
{
    [Test]
    public async Task ItPassesItsFailureOnToTheCoordinator_AndTheNextStepStillRuns()
    {
        var logger = new FakeLogger<StartupCoordinator>();
        var cleanup = Substitute.For<IStartupInstallCleanup>();
        cleanup.RunAsync(Arg.Any<CancellationToken>()).Returns<Task>(_ => throw new InvalidOperationException("broken"));
        var library = Substitute.For<IStartupStep>();
        library.Name.Returns("library");
        var coordinator = new StartupCoordinator([new InstallCleanupStartupStep(cleanup), library], logger);

        await coordinator.RunAsync();

        await cleanup.ReceivedWithAnyArgs(1).RunAsync(default);
        await library.ReceivedWithAnyArgs(1).RunAsync(default);
        await Assert.That(logger.Collector.GetSnapshot().Single(record => record.Level == LogLevel.Error).Message)
            .IsEqualTo("The startup step install clean-up failed");
    }
}