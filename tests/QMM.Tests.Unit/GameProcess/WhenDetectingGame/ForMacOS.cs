using QMM.Core.GameProcess.Services;
using QMM.Core.Processes.Models;
using QMM.Platform.MacOS.GameProcess.Services;
using QMM.Tests.Common.Processes.Services;

namespace QMM.Tests.Unit.GameProcess.WhenDetectingGame;

public class ForMacOS
{
    private static readonly string[] DefaultNames = ["Quasimorph.exe", "Quasimorph"];

    [Test]
    public async Task FindsTheNativeProcessByName_WithoutRunningPs()
    {
        var processes = new FakeRunningProcessList().With(1234, "Quasimorph");
        var runner = new ScriptedProcessRunner();

        var game = await new MacOSGameProcessDetector(processes, new GameProcessMatcher(), runner)
            .FindRunningGameAsync(DefaultNames, CancellationToken.None);

        await Assert.That(game?.Id).IsEqualTo(1234);
        await Assert.That(runner.Requests).IsEmpty();
    }

    [Test]
    public async Task FindsACrossOverProcess_FromPsArguments()
    {
        var processes = new FakeRunningProcessList().With(501, "wine64-preloader");
        var runner = new ScriptedProcessRunner().Enqueue(
            0,
            Line("    1 /sbin/launchd"),
            Line("  300 /usr/bin/grep Quasimorph"),
            Line("  501 C:\\Program Files (x86)\\GOG Galaxy\\Games\\Quasimorph\\Quasimorph.exe -force-d3d11"));

        var game = await new MacOSGameProcessDetector(processes, new GameProcessMatcher(), runner)
            .FindRunningGameAsync(DefaultNames, CancellationToken.None);

        await Assert.That(game).IsEqualTo(new RunningProcessInfo(501, "wine64-preloader"));
        await Assert.That(runner.Requests[0].FileName).IsEqualTo("ps");
    }

    [Test]
    public async Task ReturnsNull_WhenPsIsMissing()
    {
        var runner = new ScriptedProcessRunner()
            .EnqueueFailure(new Core.Processes.Exceptions.ProcessStartException("ps not found"));

        var game = await new MacOSGameProcessDetector(new FakeRunningProcessList(), new GameProcessMatcher(), runner)
            .FindRunningGameAsync(DefaultNames, CancellationToken.None);

        await Assert.That(game).IsNull();
    }

    private static ProcessOutputLine Line(string text) => new(ProcessOutputStream.StandardOutput, text);
}