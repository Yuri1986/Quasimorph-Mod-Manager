namespace QMM.Tests.Unit.Installer.WhenSyncingTheInstallerEntryVersion;

public class ForOtherCopy : InstallerEntryTestBase
{
    [Test]
    public async Task WithoutAnEntry_NothingIsWritten()
    {
        CreateSync().Sync();

        await Assert.That(Registry.Writes).IsEqualTo(0);
    }

    [Test]
    public async Task ACopyOutsideTheInstallFolder_LeavesTheEntryAlone()
    {
        // For example the portable zip unpacked somewhere else, or a developer build.
        Registry.With(Key, "InstallLocation", InstallFolder).With(Key, "DisplayVersion", "1.0.0");
        var elsewhere = Path.Combine(Path.GetTempPath(), "qmm-unit", "portable", "current");

        CreateSync(elsewhere).Sync();

        await Assert.That(Registry.GetString(Key, "DisplayVersion")).IsEqualTo("1.0.0");
    }

    [Test]
    public async Task TheInstallFolderItself_IsNotTheInstalledCopy()
    {
        // The installed executable runs from <install folder>\current, never from the install folder.
        Registry.With(Key, "InstallLocation", InstallFolder).With(Key, "DisplayVersion", "1.0.0");

        CreateSync(InstallFolder).Sync();

        await Assert.That(Registry.GetString(Key, "DisplayVersion")).IsEqualTo("1.0.0");
    }
}