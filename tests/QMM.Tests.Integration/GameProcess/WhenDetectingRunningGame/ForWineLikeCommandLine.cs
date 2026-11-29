using System.Diagnostics;

using QMM.Core.GameProcess.Abstractions;
using QMM.Core.GameProcess.Services;
using QMM.Platform.Linux.GameProcess.Services;
using QMM.Platform.MacOS.GameProcess.Services;
using QMM.Platform.Shared.Processes.Services;

namespace QMM.Tests.Integration.GameProcess.WhenDetectingRunningGame;

// A real process whose command line holds a fake game executable, as under Wine: found through /proc on Linux and
// through ps on macOS.
public class ForWineLikeCommandLine
{
    [Test]
    public async Task FindsTheProcess()
    {
        Skip.When(OperatingSystem.IsWindows(), "Windows detection uses process names only.");
        var gameName = $"QmmFakeGame{Guid.NewGuid():N}.exe";
        // Two commands, so the shell can't replace itself with sleep (bash does that for a single command), which
        // would drop the fake game name from the command line.
        var startInfo = new ProcessStartInfo("sh") { UseShellExecute = false };
        foreach (var argument in new[] { "-c", "sleep 30; exit 0", gameName })
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)!;
        try
        {
            // The shell may need a moment before its command line is visible.
            var game = await Detector().FindRunningGameAsync([gameName], CancellationToken.None);
            for (var attempt = 0; game is null && attempt < 20; attempt++)
            {
                await Task.Delay(100);
                game = await Detector().FindRunningGameAsync([gameName], CancellationToken.None);
            }

            await Assert.That(game?.Id).IsEqualTo(process.Id);
        }
        finally
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
        }
    }

    private static IGameProcessDetector Detector() => OperatingSystem.IsMacOS()
        ? new MacOSGameProcessDetector(new SystemRunningProcessList(), new GameProcessMatcher(), new SystemProcessRunner())
        : new LinuxGameProcessDetector(
            new SystemRunningProcessList(),
            new GameProcessMatcher(),
            new System.IO.Abstractions.FileSystem());
}