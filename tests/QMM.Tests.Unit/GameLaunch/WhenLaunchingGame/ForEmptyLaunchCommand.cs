using NSubstitute;

using QMM.Core.GameLaunch.Exceptions;
using QMM.Core.Processes.Models;

namespace QMM.Tests.Unit.GameLaunch.WhenLaunchingGame;

public class ForEmptyLaunchCommand : GameLauncherTestBase
{
    [Test]
    public async Task RunsThePlatformDefault()
    {
        var executable = Path.Combine(GameFolder, "Quasimorph.exe");
        Defaults.Create(GameFolder).Returns(new ProcessRequest(executable, [], GameFolder));
        RunnerReturns(Task.FromResult(0));

        await CreateLauncher().LaunchAsync();

        await Assert.That(Started!.FileName).IsEqualTo(executable);
    }

    [Test]
    public async Task WithoutDefaultAsksForALaunchCommand()
    {
        Defaults.Create(GameFolder).Returns((ProcessRequest?)null);

        var exception = await Assert.That(() => CreateLauncher().LaunchAsync()).Throws<GameLaunchException>();

        await Assert.That(exception!.Message).Contains("Set a Launch command");
    }
}