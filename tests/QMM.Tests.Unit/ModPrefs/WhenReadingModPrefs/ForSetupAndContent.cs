using QMM.Core.ModPrefs.Exceptions;
using QMM.Tests.Unit.Installation;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.ModPrefs.WhenReadingModPrefs;

public class ForSetupAndContent : InstallTestBase
{
    [Test]
    public async Task NoGameDataFolder_GivesNull()
    {
        Pipeline.Settings.CurrentValue.GameDataFolder = "  ";

        await Assert.That(await Pipeline.ModPrefs.LoadAsync()).IsNull();
    }

    [Test]
    public async Task MissingFile_GivesEmptyLists()
    {
        var prefs = await Pipeline.ModPrefs.LoadAsync();

        await Assert.That(prefs!.Order).IsEmpty();
        await Assert.That(prefs.Disabled).IsEmpty();
    }

    [Test]
    public async Task BothLists_AreRead_InOrder()
    {
        Pipeline.WriteModPrefs("""{ "Order": ["B", "A", "C"], "Disabled": ["A"] }""");

        var prefs = await Pipeline.ModPrefs.LoadAsync();

        await Assert.That(prefs!.Order).IsEquivalentTo(["B", "A", "C"], CollectionOrdering.Matching);
        await Assert.That(prefs.Disabled).IsEquivalentTo(["A"]);
    }

    [Test]
    [Arguments("{ broken")]
    [Arguments("[1, 2]")]
    [Arguments("""{ "Order": "A" }""")]
    [Arguments("""{ "Order": [1] }""")]
    [Arguments("""{ "Order": ["A"], "Order": ["B"] }""")]
    [Arguments("""{ "Disabled": [], "Disabled": [] }""")]
    public async Task UnusableFile_Throws_WithThePath(string json)
    {
        Pipeline.WriteModPrefs(json);

        var exception = await Assert.ThrowsAsync<ModPrefsUnreadableException>(() => Pipeline.ModPrefs.LoadAsync());

        await Assert.That(exception!.Path).IsEqualTo(Pipeline.ModPrefsFile);
    }
}