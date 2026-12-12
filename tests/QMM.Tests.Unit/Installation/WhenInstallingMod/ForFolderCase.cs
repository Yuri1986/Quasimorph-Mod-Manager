using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Time.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.Unit.Installation.WhenInstallingMod;

/// <summary>
/// Folder names are compared the way the OS compares paths, like the keys of <c>state.json</c>: on Linux,
/// <c>Mod</c>, <c>MOD</c> and <c>mod</c> are three folders. (The in-memory file system ignores case on Windows, so these
/// run on Linux only.)
/// </summary>
public class ForFolderCase : InstallTestBase
{
    private const ulong WorkshopId = 3300000000;

    [Test]
    [RunOn(OS.Linux)]
    public async Task FoldersInAnotherCase_AreDuplicatesOrDependencies_NotTheTarget()
    {
        Pipeline.InstallManually("Mod", "Same");
        await Pipeline.StateStore.SetAsync(new ModStateEntry(
            "Mod", "Title", "Same", new WorkshopModSource(WorkshopId), null, FakeClock.DefaultStart));
        Pipeline.InstallManually("MOD", "Same");
        Pipeline.InstallManually("mod", "Dep");
        Pipeline.DuplicateResolver.Answer = DuplicateResolution.Replace;

        var result = await Pipeline.Installer.InstallAsync(
            Pipeline.Stage("3300000000", "Same", "Title", WorkshopId, null, "Dep"));

        await Assert.That(result.Folder).IsEqualTo("Mod");
        await Assert.That(Pipeline.DuplicateResolver.Conflicts.Single().OtherFolders).IsEquivalentTo(["MOD"]);
        await Assert.That(result.ReplacedFolders).IsEquivalentTo(["MOD"]);
        await Assert.That(result.Warnings.Any(warning => warning.Contains("needs mods", StringComparison.Ordinal))).IsFalse();
        await Assert.That(FileSystem.Directory.Exists(ModPath("mod"))).IsTrue();
    }

    [Test]
    [RunOn(OS.Linux)]
    public async Task ANewFolder_NeverTakesAnotherCaseOfAnExistingFoldersName()
    {
        Pipeline.InstallManually("same", "Same");

        var result = await Pipeline.Installer.InstallAsync(Pipeline.Stage("archive", "Same"));

        await Assert.That(result.Folder).IsEqualTo("Same-2");
        await Assert.That(Pipeline.DuplicateResolver.Conflicts.Single().OtherFolders).IsEquivalentTo(["same"]);
    }
}