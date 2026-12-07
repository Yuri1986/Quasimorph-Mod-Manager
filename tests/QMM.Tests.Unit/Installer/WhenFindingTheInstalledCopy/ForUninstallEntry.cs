using QMM.Core.Installer.Models;
using QMM.Platform.Windows.Installer.Models;
using QMM.Platform.Windows.Installer.Services;
using QMM.Tests.Common.Installer.Services;

namespace QMM.Tests.Unit.Installer.WhenFindingTheInstalledCopy;

public class ForUninstallEntry
{
    private const string Key = WindowsUninstallEntry.Key;

    private static readonly string InstallFolder = Path.Combine(Path.GetTempPath(), "qmm-unit", "Quasimorph Mod Manager");

    private static readonly ApplicationFolder RunningFromInstall = new(Path.Combine(InstallFolder, "current"));

    [Test]
    public async Task TheQuotedUninstallerIsReturnedWithoutQuotes()
    {
        var uninstaller = Path.Combine(InstallFolder, "unins000.exe");
        var registry = new FakeCurrentUserRegistry()
            .With(Key, "InstallLocation", InstallFolder)
            .With(Key, "UninstallString", $"\"{uninstaller}\"");

        var found = new WindowsInstalledCopy(registry, RunningFromInstall).Find();

        await Assert.That(found).IsEqualTo(new InstalledCopyInfo(InstallFolder, uninstaller));
    }

    [Test]
    public async Task AnEntryWithoutUninstaller_IsFoundWithNone()
    {
        var registry = new FakeCurrentUserRegistry().With(Key, "InstallLocation", InstallFolder);

        await Assert.That(new WindowsInstalledCopy(registry, RunningFromInstall).Find()!.UninstallerPath).IsNull();
    }

    [Test]
    public async Task AnEntryForAnotherFolder_IsNotTheRunningCopy()
    {
        var registry = new FakeCurrentUserRegistry().With(Key, "InstallLocation", InstallFolder);
        var elsewhere = new ApplicationFolder(Path.Combine(Path.GetTempPath(), "qmm-unit", "portable", "current"));

        await Assert.That(new WindowsInstalledCopy(registry, elsewhere).Find()).IsNull();
    }

    [Test]
    public async Task NoEntry_NoCopy()
    {
        await Assert.That(new WindowsInstalledCopy(new FakeCurrentUserRegistry(), RunningFromInstall).Find()).IsNull();
    }
}