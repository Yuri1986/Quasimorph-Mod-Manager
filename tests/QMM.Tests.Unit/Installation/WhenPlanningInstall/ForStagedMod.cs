using QMM.Core.Installation.Models;

namespace QMM.Tests.Unit.Installation.WhenPlanningInstall;

/// <summary>
/// The plan names the mods folder, the staged root, the title, the target folder, the installed mods and the other
/// folders with the same <c>UniqueModName</c>.
/// </summary>
public class ForStagedMod : InstallTestBase
{
    private const ulong WorkshopId = 3348894966;

    [Test]
    public async Task ANewMod_HasItsRootTitleAndTarget_AndNoDuplicates()
    {
        Pipeline.InstallManually("Unrelated", "Unrelated");
        var source = Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", WorkshopId);

        var plan = await Pipeline.Planner.PlanAsync(source);

        await Assert.That(plan.ModsFolder).IsEqualTo(Pipeline.ModsFolder);
        await Assert.That(plan.Root.Path).IsEqualTo(source.SourceFolder);
        await Assert.That(plan.Root.Manifest.UniqueModName).IsEqualTo("DoubleBackpack");
        await Assert.That(plan.Title).IsEqualTo("Double Backpack Size");
        await Assert.That(plan.Target).IsEqualTo(new TargetFolder("3348894966 Double Backpack Size", TargetFolderReason.New));
        await Assert.That(plan.Mods.Select(mod => mod.Folder)).IsEquivalentTo(["Unrelated"]);
        await Assert.That(plan.DuplicateMods).IsEmpty();
    }

    [Test]
    public async Task AnEmptyTitle_IsTheUniqueModName()
    {
        var plan = await Pipeline.Planner.PlanAsync(Pipeline.Stage("archive", "DoubleBackpack"));

        await Assert.That(plan.Title).IsEqualTo("DoubleBackpack");
    }

    [Test]
    public async Task OtherFoldersWithTheSameUniqueModName_AreDuplicates_ButNotTheTarget()
    {
        Pipeline.InstallManually("3348894966 Old Title", "DoubleBackpack");
        Pipeline.InstallManually("Manual copy", "DoubleBackpack");
        Pipeline.InstallManually("Unrelated", "Unrelated");

        var plan = await Pipeline.Planner.PlanAsync(
            Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", WorkshopId));

        await Assert.That(plan.Target.Folder).IsEqualTo("3348894966 Old Title");
        await Assert.That(plan.DuplicateMods.Select(mod => mod.Folder)).IsEquivalentTo(["Manual copy"]);
    }
}