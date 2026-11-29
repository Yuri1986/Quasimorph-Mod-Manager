using NSubstitute;

using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.Operations.WhenCheckingOperation;

public class ForRunningGame : OperationsTestBase
{
    [Test]
    public async Task CannotStartAnOperationThatNeedsTheGameClosed()
    {
        StartGame("Quasimorph.exe");

        var result = await Preflight.CheckAsync(Operation.Install, CancellationToken.None);

        await Assert.That(result.CanStart).IsFalse();
        await Assert.That(result.RunningGame!.Name).IsEqualTo("Quasimorph.exe");
        await Assert.That(result.InvalidSettings).IsEmpty();
    }

    [Test]
    public async Task LooksForTheConfiguredProcessNames()
    {
        Current.GameProcessNames = ["Custom.exe"];

        _ = await Preflight.CheckAsync(Operation.Update, CancellationToken.None);

        await GameDetector.Received(1).FindRunningGameAsync(
            Arg.Is<IReadOnlyCollection<string>>(names => names.Count == 1 && names.Contains("Custom.exe")),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task CanStartAnOperationThatDoesNotNeedTheGameClosed()
    {
        StartGame();

        var result = await Preflight.CheckAsync(Operation.Scan, CancellationToken.None);

        await Assert.That(result.CanStart).IsTrue();
        await GameDetector.DidNotReceiveWithAnyArgs().FindRunningGameAsync(default!, default);
    }
}