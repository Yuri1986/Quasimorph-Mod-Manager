using QMM.App.Dialogs.Models;
using QMM.App.Operations.Models;
using QMM.App.Operations.Services;
using QMM.Core.Operations.Models;
using QMM.Core.Operations.Services;

namespace QMM.Tests.Unit.Operations.WhenGuardingOperation;

public class ForRunningGame : GuardTestBase
{
    // Every operation the catalogue marks as needing the game closed, so a new one can't be left out.
    public static IEnumerable<Operation> RuleFiveOperations()
    {
        var catalogue = new OperationRequirementsCatalogue();
        return Enum.GetValues<Operation>().Where(operation => catalogue.Get(operation).RequiresGameClosed);
    }

    [Test]
    [MethodDataSource(nameof(RuleFiveOperations))]
    public async Task RefusesAndSaysTheGameIsRunning(Operation operation)
    {
        StartGame("Quasimorph.exe");

        var decision = await Guard.EnsureAsync(operation);

        await Assert.That(decision).IsEqualTo(GuardDecision.Refused);
        var dialog = Dialogs.Shown.Single();
        await Assert.That(dialog.Message!).Contains("Quasimorph is running (Quasimorph.exe)");
        await Assert.That(dialog.Buttons).IsEquivalentTo([DialogTexts.CloseButton]);
    }

    [Test]
    public async Task LetsOperationsThatDoNotChangeModsProceed()
    {
        StartGame();

        var decision = await Guard.EnsureAsync(Operation.Launch);

        await Assert.That(decision).IsEqualTo(GuardDecision.Proceed);
        await Assert.That(Dialogs.Shown).IsEmpty();
    }
}