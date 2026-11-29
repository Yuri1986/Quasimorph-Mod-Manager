using QMM.Core.GameProcess.Services;
using QMM.Platform.Windows.GameProcess.Services;
using QMM.Tests.Common.Processes.Services;

namespace QMM.Tests.Unit.GameProcess.WhenDetectingGame;

public class ForWindows
{
    private static readonly string[] DefaultNames = ["Quasimorph.exe", "Quasimorph"];

    [Test]
    public async Task FindsTheProcessByName()
    {
        var processes = new FakeRunningProcessList().With(10, "explorer").With(42, "Quasimorph");

        var game = await new WindowsGameProcessDetector(processes, new GameProcessMatcher())
            .FindRunningGameAsync(DefaultNames, CancellationToken.None);

        await Assert.That(game?.Id).IsEqualTo(42);
    }

    [Test]
    public async Task ReturnsNull_WhenTheGameIsNotRunning()
    {
        var processes = new FakeRunningProcessList().With(10, "explorer");

        var game = await new WindowsGameProcessDetector(processes, new GameProcessMatcher())
            .FindRunningGameAsync(DefaultNames, CancellationToken.None);

        await Assert.That(game).IsNull();
    }
}