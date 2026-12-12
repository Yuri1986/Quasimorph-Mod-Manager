using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.Library.WhenDetectingProblems;

/// <summary>
/// Spec acceptance test 6: a manual <c>MCM</c> folder and the Workshop copy of Mod Configuration Menu share
/// <c>Crynano_ModConfigMenu</c>.
/// </summary>
public class ForDuplicateMcm
{
    private readonly LibraryFixture _fixture = new();

    [Test]
    public async Task TheDuplicateIsReported_WithBothFolders()
    {
        InstalledMod[] mods =
        [
            _fixture.Mod("MCM", "Crynano_ModConfigMenu"),
            _fixture.Mod("3469678797 Mod Configuration Menu", "Crynano_ModConfigMenu", new WorkshopModSource(3469678797)),
            _fixture.Mod("blvcknwh1te_QM_MCM_IngameMenu", "blvcknwh1te_QM_MCM_IngameMenu", dependencies: ["Crynano_ModConfigMenu"]),
        ];

        var problems = new ModProblemDetector().Detect(mods, null);

        var duplicate = problems.Single();
        await Assert.That(duplicate.Kind).IsEqualTo(ModProblemKind.DuplicateUniqueModName);
        await Assert.That(duplicate.UniqueModName).IsEqualTo("Crynano_ModConfigMenu");
        await Assert.That(duplicate.Folders).IsEquivalentTo(["3469678797 Mod Configuration Menu", "MCM"]);
    }

    [Test]
    public async Task NamesDifferingOnlyInCase_AreNotDuplicates()
    {
        InstalledMod[] mods = [_fixture.Mod("MCM", "Crynano_ModConfigMenu"), _fixture.Mod("Other", "crynano_modconfigmenu")];

        await Assert.That(new ModProblemDetector().Detect(mods, null)).IsEmpty();
    }
}