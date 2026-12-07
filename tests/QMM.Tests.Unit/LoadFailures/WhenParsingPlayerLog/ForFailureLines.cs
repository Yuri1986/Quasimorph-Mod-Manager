using QMM.Core.LoadFailures.Services;
using QMM.Tests.Common.AppData.Services;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.LoadFailures.WhenParsingPlayerLog;

/// <summary>
/// Spec "Load-failure panel": <c>Failed init mod in Mods\&lt;folder&gt;</c> lines of <c>Player.log</c>.
/// </summary>
public class ForFailureLines
{
    private const string Log = """
        Mods list:
        Mod ItemIntelligence loaded.
        Failed init mod in Mods\blvcknwh1te_QM_MCM_IngameMenu directory, reason: System.IO.FileNotFoundException: Could not load file or assembly 'MCM, Version=1.7.1.0, Culture=neutral, PublicKeyToken=null' or one of its dependencies.
        File name: 'MCM, Version=1.7.1.0, Culture=neutral, PublicKeyToken=null'
          at Something.Init () [0x00000] in <00000000000000000000000000000000>:0
        Failed init mod in Mods\3781456854 Upgradeable Backpacks directory, reason: System.Exception: boom
        Failed init mod in Mods\blvcknwh1te_QM_MCM_IngameMenu directory, reason: a second report
        """;

    private static async Task<IReadOnlyList<Core.LoadFailures.Models.ModLoadFailure>> ParseAsync(
        string text,
        StringComparison pathComparison = StringComparison.Ordinal)
    {
        using var reader = new StringReader(text);
        var location = new FixedAppDataLocation(Path.GetTempPath()) { PathComparison = pathComparison };
        return await new PlayerLogParser(location).ParseAsync(reader);
    }

    [Test]
    public async Task EachFailingFolder_IsListedOnce_WithTheFirstLineOfItsReason()
    {
        var failures = await ParseAsync(Log);

        await Assert.That(failures.Count).IsEqualTo(2);
        await Assert.That(failures[0].Folder).IsEqualTo("blvcknwh1te_QM_MCM_IngameMenu");
        await Assert.That(failures[0].Reason).StartsWith("System.IO.FileNotFoundException: Could not load file or assembly 'MCM, Version=1.7.1.0");
        await Assert.That(failures[0].Reason).EndsWith("or one of its dependencies.");
        await Assert.That(failures[1].Folder).IsEqualTo("3781456854 Upgradeable Backpacks");
        await Assert.That(failures[1].Reason).IsEqualTo("System.Exception: boom");
    }

    [Test]
    [Arguments(@"Failed init mod in mods/ShowHunger directory, reason: x")]
    [Arguments(@"Failed init mod in C:\Games\Quasimorph\mods\ShowHunger directory, reason: x")]
    [Arguments(@"Failed init mod in Z:\games\Quasimorph\Mods\ShowHunger\ directory, reason: x")]
    [Arguments("[12:00:01] Failed init mod in Mods\\ShowHunger directory, reason: x\r")]
    public async Task SlashesCaseAndLeadingPaths_AreAccepted(string line)
    {
        var failure = (await ParseAsync(line)).Single();

        await Assert.That(failure.Folder).IsEqualTo("ShowHunger");
        await Assert.That(failure.Reason).IsEqualTo("x");
    }

    [Test]
    public async Task FoldersDifferingInCase_AreTwoFailures_WhenTheOsComparesPathsExactly()
    {
        var failures = await ParseAsync(
            "Failed init mod in Mods\\Mod directory, reason: a\nFailed init mod in Mods\\mod directory, reason: b\n",
            StringComparison.Ordinal);

        await Assert.That(failures.Select(failure => failure.Folder)).IsEquivalentTo(["Mod", "mod"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task FoldersDifferingInCase_AreOneFailure_WhenTheOsIgnoresCase()
    {
        var failures = await ParseAsync(
            "Failed init mod in Mods\\Mod directory, reason: a\nFailed init mod in Mods\\mod directory, reason: b\n",
            StringComparison.OrdinalIgnoreCase);

        var failure = failures.Single();
        await Assert.That(failure.Folder).IsEqualTo("Mod");
        await Assert.That(failure.Reason).IsEqualTo("a");
    }

    [Test]
    public async Task OtherLines_GiveNothing()
    {
        await Assert.That(await ParseAsync("Mod ShowHunger loaded.\nFailed to load something else\n")).IsEmpty();
    }
}