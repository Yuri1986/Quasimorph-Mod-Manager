using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.Operations.WhenCheckingOperation;

public class ForValidSetup : OperationsTestBase
{
    public static IEnumerable<Operation> Operations() => Enum.GetValues<Operation>();

    [Test]
    [MethodDataSource(nameof(Operations))]
    public async Task CanStart(Operation operation)
    {
        var result = await Preflight.CheckAsync(operation, CancellationToken.None);

        await Assert.That(result.CanStart).IsTrue();
        await Assert.That(result.Requirements.Operation).IsEqualTo(operation);
    }
}