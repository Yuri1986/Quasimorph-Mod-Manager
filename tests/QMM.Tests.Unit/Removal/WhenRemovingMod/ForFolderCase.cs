using QMM.Tests.Unit.Installation;

using TUnit.Core.Enums;

namespace QMM.Tests.Unit.Removal.WhenRemovingMod;

/// <summary>
/// The folder to remove is found the way the OS compares paths. (The in-memory file system ignores case on Windows,
/// so this runs on Linux only.)
/// </summary>
public class ForFolderCase : InstallTestBase
{
    [Test]
    [RunOn(OS.Linux)]
    public async Task AnotherCaseOfTheName_NeverRemovesTheFolder()
    {
        Pipeline.InstallManually("Mod", "Same");

        await Assert.That(() => Pipeline.Remover.RemoveAsync("mod")).Throws<DirectoryNotFoundException>();

        await Assert.That(FileSystem.Directory.Exists(ModPath("Mod"))).IsTrue();
        await Assert.That(Pipeline.SystemTrash.Calls).IsEmpty();
    }
}