using QMM.Core.GameLaunch.Exceptions;
using QMM.Core.Processes.Exceptions;

namespace QMM.Tests.Unit.GameLaunch.WhenLaunchingGame;

public class ForEarlyExit : GameLauncherTestBase
{
    public ForEarlyExit()
    {
        Current.LaunchCommand = "game";
    }

    [Test]
    public async Task AnErrorCodeIsReported()
    {
        RunnerReturns(Task.FromResult(3));

        var exception = await Assert.That(() => CreateLauncher().LaunchAsync()).Throws<GameLaunchException>();

        await Assert.That(exception!.Message).Contains("exit code 3");
    }

    [Test]
    public async Task AFailedStartIsReported()
    {
        RunnerReturns(Task.FromException<int>(new ProcessStartException("not found")));

        var exception = await Assert.That(() => CreateLauncher().LaunchAsync()).Throws<GameLaunchException>();

        await Assert.That(exception!.Message).StartsWith("Couldn't start game");
    }

    [Test]
    public async Task StillRunningCountsAsStarted()
    {
        RunnerReturns(new TaskCompletionSource<int>().Task);

        var launch = CreateLauncher().LaunchAsync();
        await Assert.That(launch.IsCompleted).IsFalse();

        Time.Advance(EarlyExitWait);
        await launch.WaitAsync(TimeSpan.FromSeconds(10));

        await Assert.That(Started).IsNotNull();
    }
}