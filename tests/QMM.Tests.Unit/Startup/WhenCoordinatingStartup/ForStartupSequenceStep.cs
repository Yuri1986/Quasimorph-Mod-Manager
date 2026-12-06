using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Models;
using QMM.App.Startup.Services;

namespace QMM.Tests.Unit.Startup.WhenCoordinatingStartup;

public class ForStartupSequenceStep
{
    private readonly IStartupSequence _sequence = Substitute.For<IStartupSequence>();

    [Test]
    public async Task ItIsSkippedWhenQmmExitsAfterStartup()
    {
        var step = new StartupSequenceStep(
            _sequence,
            StartupOptions.Default with { ExitAfterStartup = true },
            new FakeLogger<StartupSequenceStep>());

        await step.RunAsync();

        await _sequence.DidNotReceiveWithAnyArgs().RunAsync(default);
    }

    [Test]
    public async Task ItRunsTheSequenceOtherwise()
    {
        var step = new StartupSequenceStep(_sequence, StartupOptions.Default, new FakeLogger<StartupSequenceStep>());

        await step.RunAsync();

        await _sequence.ReceivedWithAnyArgs(1).RunAsync(default);
    }
}