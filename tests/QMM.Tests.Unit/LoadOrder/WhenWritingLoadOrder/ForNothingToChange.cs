using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.LoadOrder.WhenWritingLoadOrder;

public class ForNothingToChange : LoadOrderTestBase
{
    [Test]
    public async Task SavingTheFilesOwnOrder_ReturnsItButLogsNoSave()
    {
        Pipeline.WriteModPrefs("""{ "Order": ["A", "B"], "Disabled": ["B"] }""");

        var result = await Service.SaveAsync(new ModLoadOrder(["A", "B"], ["B"]));

        await Assert.That(string.Join(",", result!.Order)).IsEqualTo("A,B");
        await Assert.That(Logger.Collector.Count).IsEqualTo(0);
        await Assert.That(Backups()).IsEmpty();
    }

    [Test]
    public async Task ACleanUpThatRemovesNothing_LogsNothing()
    {
        Pipeline.WriteModPrefs("""{ "Order": ["A"], "Disabled": [] }""");

        var result = await Service.CleanUpAsync([Fixture.Mod("a", "A")]);

        await Assert.That(result.LoadOrder).IsNotNull();
        await Assert.That(result.Removed).IsEmpty();
        await Assert.That(Logger.Collector.Count).IsEqualTo(0);
    }
}