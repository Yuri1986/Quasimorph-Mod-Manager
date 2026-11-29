using QMM.Core.Library.Models;
using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Library.WhenDetectingProblems;

public class ForDependencies : LibraryTestBase
{
    private readonly ModProblemDetector _detector = new();

    [Test]
    public async Task AMissingDependency_IsReported()
    {
        CreateMod("Planner", "MagnumUpgradePlanner", "Crynano_ModConfigMenu");

        var problems = _detector.Detect(await CreateScanner().ScanAsync(ModsFolder), null);

        await Assert.That(problems).IsEquivalentTo([
            new ModProblem(ModProblemKind.MissingDependency, ["Planner"], "MagnumUpgradePlanner", "Crynano_ModConfigMenu"),
        ], new ProblemComparer());
    }

    [Test]
    public async Task ADependencyProvidedOnlyByADisabledMod_IsMissing()
    {
        CreateMod("Planner", "MagnumUpgradePlanner", "Crynano_ModConfigMenu");
        CreateMod("MCM", "Crynano_ModConfigMenu");
        var order = new ModLoadOrder(["Crynano_ModConfigMenu", "MagnumUpgradePlanner"], ["Crynano_ModConfigMenu"]);

        var problems = _detector.Detect(await CreateScanner().ScanAsync(ModsFolder), order);

        await Assert.That(problems.Single().Kind).IsEqualTo(ModProblemKind.MissingDependency);
    }

    [Test]
    public async Task ADisabledMod_IsNotCheckedForItsOwnDependencies()
    {
        CreateMod("Planner", "MagnumUpgradePlanner", "Crynano_ModConfigMenu");
        var order = new ModLoadOrder(["MagnumUpgradePlanner"], ["MagnumUpgradePlanner"]);

        await Assert.That(_detector.Detect(await CreateScanner().ScanAsync(ModsFolder), order)).IsEmpty();
    }

    [Test]
    public async Task LoadingBeforeADependency_IsReported()
    {
        CreateMod("MCM", "Crynano_ModConfigMenu");
        CreateMod("Ingame", "blvcknwh1te_QM_MCM_IngameMenu", "Crynano_ModConfigMenu");
        var order = new ModLoadOrder(["blvcknwh1te_QM_MCM_IngameMenu", "Crynano_ModConfigMenu"], []);

        var problems = _detector.Detect(await CreateScanner().ScanAsync(ModsFolder), order);

        await Assert.That(problems).IsEquivalentTo([
            new ModProblem(ModProblemKind.LoadsBeforeDependency, ["Ingame"], "blvcknwh1te_QM_MCM_IngameMenu", "Crynano_ModConfigMenu"),
        ], new ProblemComparer());
    }

    [Test]
    public async Task TheRightOrder_OrAModMissingFromOrder_IsFine()
    {
        CreateMod("MCM", "Crynano_ModConfigMenu");
        CreateMod("Ingame", "blvcknwh1te_QM_MCM_IngameMenu", "Crynano_ModConfigMenu");
        CreateMod("New", "NewMod", "Crynano_ModConfigMenu");
        var order = new ModLoadOrder(["Crynano_ModConfigMenu", "blvcknwh1te_QM_MCM_IngameMenu"], []);

        await Assert.That(_detector.Detect(await CreateScanner().ScanAsync(ModsFolder), order)).IsEmpty();
    }

    [Test]
    public async Task ManifestProblems_AreReported()
    {
        CreateMod("NoManifest", null);
        CreateModWithManifestText("Broken", "{ }");

        var problems = _detector.Detect(await CreateScanner().ScanAsync(ModsFolder), null);

        await Assert.That(problems.Select(problem => (problem.Kind, problem.Folders.Single()))).IsEquivalentTo([
            (ModProblemKind.InvalidManifest, "Broken"),
            (ModProblemKind.MissingManifest, "NoManifest"),
        ]);
        await Assert.That(problems.Single(problem => problem.Kind == ModProblemKind.InvalidManifest).Detail).IsNotNull();
    }
}