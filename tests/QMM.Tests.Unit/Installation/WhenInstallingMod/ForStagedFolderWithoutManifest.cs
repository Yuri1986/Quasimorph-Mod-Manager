using QMM.Core.Installation.Exceptions;
using QMM.Tests.Common.Installation.Services;

namespace QMM.Tests.Unit.Installation.WhenInstallingMod;

/// <summary>
/// Install path step 2 through the installer: a staged folder without a manifest installs nothing.
/// </summary>
public class ForStagedFolderWithoutManifest : InstallTestBase
{
    [Test]
    public async Task NoManifest_FailsWithAClearMessage_AndInstallsNothing()
    {
        var folder = FileSystem.Path.Combine(Pipeline.StagingFolder, "empty");
        FileSystem.Directory.CreateDirectory(FileSystem.Path.Combine(folder, "a"));
        FileSystem.Directory.CreateDirectory(FileSystem.Path.Combine(folder, "b"));

        var exception = await Assert.ThrowsAsync<ModInstallException>(() =>
            Pipeline.Installer.InstallAsync(new FakeModSource(FileSystem, folder, "Empty", null)));

        await Assert.That(exception!.Message).Contains("no modmanifest.json");
        await Assert.That(FileSystem.Directory.GetDirectories(Pipeline.ModsFolder)).IsEmpty();
    }
}