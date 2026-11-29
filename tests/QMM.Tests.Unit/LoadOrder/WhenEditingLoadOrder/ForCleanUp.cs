using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Services;

namespace QMM.Tests.Unit.LoadOrder.WhenEditingLoadOrder;

public class ForCleanUp
{
    [Test]
    public async Task EntriesForModsThatArentInstalled_AreRemovedFromBothLists()
    {
        var installed = new HashSet<string>(["A", "C"], StringComparer.Ordinal);

        var result = new LoadOrderEditor().CleanUp(new ModLoadOrder(["A", "Gone", "C", "Old"], ["Gone", "C"]), installed);

        await Assert.That(string.Join(",", result.Order)).IsEqualTo("A,C");
        await Assert.That(string.Join(",", result.Disabled)).IsEqualTo("C");
    }
}