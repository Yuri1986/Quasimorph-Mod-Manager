using QMM.Core.Library.Models;
using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Library.WhenDetectingProblems;

/// <summary>
/// Spec acceptance test 6: a manual <c>MCM</c> folder and the Workshop copy of Mod Configuration Menu share
/// <c>Crynano_ModConfigMenu</c>.
/// </summary>
public class ForDuplicateMcm : LibraryTestBase
{
    [Test]
    public async Task TheDuplicateIsReported_WithBothFolders()
    {
        CreateMod("MCM", "Crynano_ModConfigMenu");
        CreateMod("3469678797 Mod Configuration Menu", "Crynano_ModConfigMenu");
        CreateMod("blvcknwh1te_QM_MCM_IngameMenu", "blvcknwh1te_QM_MCM_IngameMenu", "Crynano_ModConfigMenu");
        var mods = await CreateScanner().ScanAsync(ModsFolder);

        var problems = new ModProblemDetector().Detect(mods, null);

        var duplicate = problems.Single();
        await Assert.That(duplicate.Kind).IsEqualTo(ModProblemKind.DuplicateUniqueModName);
        await Assert.That(duplicate.UniqueModName).IsEqualTo("Crynano_ModConfigMenu");
        await Assert.That(duplicate.Folders).IsEquivalentTo(["3469678797 Mod Configuration Menu", "MCM"]);
        await Assert.That(mods.Single(mod => mod.Folder == "MCM").Source).IsTypeOf<ManualModSource>();
        await Assert.That(mods.Single(mod => mod.Folder.StartsWith("3469678797", StringComparison.Ordinal)).Source)
            .IsEqualTo(new WorkshopModSource(3469678797));
    }

    [Test]
    public async Task NamesDifferingOnlyInCase_AreNotDuplicates()
    {
        CreateMod("MCM", "Crynano_ModConfigMenu");
        CreateMod("Other", "crynano_modconfigmenu");
        var mods = await CreateScanner().ScanAsync(ModsFolder);

        await Assert.That(new ModProblemDetector().Detect(mods, null)).IsEmpty();
    }
}