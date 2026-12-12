using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.Library.WhenDetectingProblems;

public class ForDependencies
{
    private readonly ModProblemDetector _detector = new();
    private readonly LibraryFixture _fixture = new();

    private InstalledMod Planner() => _fixture.Mod("Planner", "MagnumUpgradePlanner", dependencies: ["Crynano_ModConfigMenu"]);

    private InstalledMod Mcm() => _fixture.Mod("MCM", "Crynano_ModConfigMenu");

    private InstalledMod Ingame() =>
        _fixture.Mod("Ingame", "blvcknwh1te_QM_MCM_IngameMenu", dependencies: ["Crynano_ModConfigMenu"]);

    [Test]
    public async Task AMissingDependency_IsReported()
    {
        var problems = _detector.Detect([Planner()], null);

        await Assert.That(problems).IsEquivalentTo([
            new ModProblem(ModProblemKind.MissingDependency, ["Planner"], "MagnumUpgradePlanner", "Crynano_ModConfigMenu"),
        ], new ProblemComparer());
    }

    [Test]
    public async Task ADependencyProvidedOnlyByADisabledMod_IsMissing()
    {
        var order = new ModLoadOrder(["Crynano_ModConfigMenu", "MagnumUpgradePlanner"], ["Crynano_ModConfigMenu"]);

        var problems = _detector.Detect([Planner(), Mcm()], order);

        await Assert.That(problems.Single().Kind).IsEqualTo(ModProblemKind.MissingDependency);
    }

    [Test]
    public async Task ADisabledMod_IsNotCheckedForItsOwnDependencies()
    {
        var order = new ModLoadOrder(["MagnumUpgradePlanner"], ["MagnumUpgradePlanner"]);

        await Assert.That(_detector.Detect([Planner()], order)).IsEmpty();
    }

    [Test]
    public async Task LoadingBeforeADependency_IsReported()
    {
        var order = new ModLoadOrder(["blvcknwh1te_QM_MCM_IngameMenu", "Crynano_ModConfigMenu"], []);

        var problems = _detector.Detect([Mcm(), Ingame()], order);

        await Assert.That(problems).IsEquivalentTo([
            new ModProblem(ModProblemKind.LoadsBeforeDependency, ["Ingame"], "blvcknwh1te_QM_MCM_IngameMenu", "Crynano_ModConfigMenu"),
        ], new ProblemComparer());
    }

    [Test]
    public async Task TheRightOrder_OrAModMissingFromOrder_IsFine()
    {
        var mods = new[] { Mcm(), Ingame(), _fixture.Mod("New", "NewMod", dependencies: ["Crynano_ModConfigMenu"]) };
        var order = new ModLoadOrder(["Crynano_ModConfigMenu", "blvcknwh1te_QM_MCM_IngameMenu"], []);

        await Assert.That(_detector.Detect(mods, order)).IsEmpty();
    }

    [Test]
    public async Task ManifestProblems_AreReported()
    {
        var broken = _fixture.WithoutManifest("Broken") with
        {
            Manifest = new ManifestReadResult(ManifestStatus.Invalid, null, "UniqueModName is missing"),
        };

        var problems = _detector.Detect([_fixture.WithoutManifest("NoManifest"), broken], null);

        await Assert.That(problems.Select(problem => (problem.Kind, problem.Folders.Single()))).IsEquivalentTo([
            (ModProblemKind.InvalidManifest, "Broken"),
            (ModProblemKind.MissingManifest, "NoManifest"),
        ]);
        await Assert.That(problems.Single(problem => problem.Kind == ModProblemKind.InvalidManifest).Detail)
            .IsEqualTo("UniqueModName is missing");
    }
}