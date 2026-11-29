using QMM.Core.GameLaunch.Exceptions;

namespace QMM.Tests.Unit.GameLaunch.WhenLaunchingGame;

public class ForLaunchCommand : GameLauncherTestBase
{
    [Test]
    public async Task RunsTheCommandInTheGameFolder()
    {
        Current.LaunchCommand = "xdg-open heroic://launch/gog/1429058266";
        RunnerReturns(Task.FromResult(0));

        await CreateLauncher().LaunchAsync();

        await Assert.That(Started!.FileName).IsEqualTo("xdg-open");
        await Assert.That(Started.Arguments).IsEquivalentTo(["heroic://launch/gog/1429058266"]);
        await Assert.That(Started.WorkingDirectory).IsEqualTo(GameFolder);
    }

    [Test]
    public async Task ABrokenCommandSaysWhy()
    {
        Current.LaunchCommand = "\"wine";

        var exception = await Assert.That(() => CreateLauncher().LaunchAsync())
            .Throws<GameLaunchException>();

        await Assert.That(exception!.Message).StartsWith("Launch command:");
    }
}