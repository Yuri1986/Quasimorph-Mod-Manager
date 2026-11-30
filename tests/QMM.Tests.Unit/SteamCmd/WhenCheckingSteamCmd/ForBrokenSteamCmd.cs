using QMM.Core.Processes.Exceptions;
using QMM.Core.SteamCmd.Services;
using QMM.Tests.Common.SteamCmd.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenCheckingSteamCmd;

public sealed class ForBrokenSteamCmd : CheckTestBase
{
    [Test]
    public async Task MissingLibrariesKeepTheDistroHint()
    {
        EnqueueRun(127, SteamCmdOutputSamples.Missing32BitLoader);

        var result = await CheckAsync();

        await Assert.That(result.Problem!.Message).IsEqualTo("SteamCMD can't start because system libraries are missing.");
        await Assert.That(result.Problem.Hint).IsEqualTo(FakeSteamCmdPlatform.Hint);
        await Assert.That(Runner.Requests.Count).IsEqualTo(1);
    }

    [Test]
    public async Task TwoNonZeroExitsSuggestDownloadingAgain()
    {
        EnqueueRun(7);
        EnqueueRun(8);

        var result = await CheckAsync();

        await Assert.That(result.Problem!.Message).IsEqualTo("SteamCMD exited with code 8. Its output is in the log.");
        await Assert.That(result.Problem.Hint).IsEqualTo(SteamCmdHealthChecker.ReinstallHint);
    }

    [Test]
    public async Task ASteamCmdThatCannotStartSuggestsDownloadingAgain()
    {
        Runner.EnqueueFailure(new ProcessStartException("Permission denied"));

        var result = await CheckAsync();

        await Assert.That(result.Problem!.Message).StartsWith("SteamCMD couldn't be started:");
        await Assert.That(result.Problem.Hint).IsEqualTo(SteamCmdHealthChecker.ReinstallHint);
    }

    [Test]
    public async Task AFolderWithoutTheExecutableFailsWithoutRunningAnything()
    {
        var empty = FileSystem.Path.Combine(Folder, "empty");
        FileSystem.Directory.CreateDirectory(empty);

        var result = await CheckAsync(empty);

        await Assert.That(result.Problem!.Message).IsEqualTo($"{empty} doesn't contain steamcmd.sh.");
        await Assert.That(result.Problem.Hint).IsEqualTo(SteamCmdHealthChecker.ReinstallHint);
        await Assert.That(Runner.Requests).IsEmpty();
    }

    [Test]
    public async Task ARelativeFolderIsRefused()
    {
        var result = await CheckAsync("steamcmd");

        await Assert.That(result.Problem!.Message).IsEqualTo("SteamCMD folder: steamcmd isn't an absolute path");
        await Assert.That(Runner.Requests).IsEmpty();
    }
}