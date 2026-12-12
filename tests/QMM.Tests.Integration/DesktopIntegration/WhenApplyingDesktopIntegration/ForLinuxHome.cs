using System.IO.Abstractions;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.DesktopIntegration.Models;
using QMM.Core.DesktopIntegration.Services;
using QMM.Platform.Linux.DesktopIntegration.Services;
using QMM.Platform.Linux.Host.Services;
using QMM.Tests.Common.Host.Services;
using QMM.Tests.Common.Processes.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.Integration.DesktopIntegration.WhenApplyingDesktopIntegration;

/// <summary>
/// The real Linux integration on a temp home folder: entries, icon and file modes are real files. <c>gio</c> is
/// scripted, so nothing outside the temp folder is touched.
/// </summary>
[ExcludeOn(OS.Windows)]
[UnsupportedOSPlatform("windows")]
public sealed class ForLinuxHome : IDisposable
{
    private static readonly byte[] IconBytes = [0x89, 0x50, 0x4E, 0x47];

    private readonly string _home = Directory.CreateTempSubdirectory("qmm-desktop-").FullName;
    private readonly FakeSystemEnvironment _environment = new();
    private readonly ScriptedProcessRunner _processes = new();

    public ForLinuxHome()
    {
        _environment.WithFolder(Environment.SpecialFolder.UserProfile, _home);
        Directory.CreateDirectory(Desktop);
    }

    private string MenuEntry => Path.Combine(_home, ".local", "share", "applications", "quasimorph-mod-manager.desktop");

    private string Icon => Path.Combine(_home, ".local", "share", "icons", "hicolor", "512x512", "apps", "quasimorph-mod-manager.png");

    private string Desktop => Path.Combine(_home, "Desktop");

    private string DesktopShortcut => Path.Combine(Desktop, "quasimorph-mod-manager.desktop");

    public void Dispose() => Directory.Delete(_home, recursive: true);

    [Test]
    public async Task TheMenuEntryAndIconAreWritten_AndPointAtTheExecutable()
    {
        var integration = Create("/opt/qmm/QMM");

        await integration.ApplyAsync(new DesktopIntegrationState(MenuEntry: true, DesktopShortcut: false));

        await Assert.That(File.ReadAllText(MenuEntry)).Contains("Exec=\"/opt/qmm/QMM\"\n");
        await Assert.That(File.ReadAllBytes(Icon)).IsEquivalentTo(IconBytes);
        await Assert.That(File.GetUnixFileMode(MenuEntry).HasFlag(UnixFileMode.UserExecute)).IsTrue();
        await Assert.That(File.Exists(DesktopShortcut)).IsFalse();
        await Assert.That(await integration.GetStateAsync()).IsEqualTo(new DesktopIntegrationState(true, false));
    }

    [Test]
    public async Task TheAppImageFileIsLaunched_NotTheMountedExecutable()
    {
        _environment.WithVariable("APPIMAGE", "/home/u/Apps/QMM.AppImage");
        var integration = Create("/tmp/.mount_QMMabc/usr/bin/QMM");

        await integration.ApplyAsync(new DesktopIntegrationState(MenuEntry: true, DesktopShortcut: false));

        await Assert.That(File.ReadAllText(MenuEntry)).Contains("Exec=\"/home/u/Apps/QMM.AppImage\"\n");
    }

    [Test]
    public async Task TheDesktopShortcutGoesToTheXdgDesktopFolder_AndIsTrusted()
    {
        var bureau = Path.Combine(_home, "Bureau");
        Directory.CreateDirectory(bureau);
        Directory.CreateDirectory(Path.Combine(_home, ".config"));
        File.WriteAllText(
            Path.Combine(_home, ".config", "user-dirs.dirs"),
            "# written by xdg-user-dirs-update\nXDG_DESKTOP_DIR=\"$HOME/Bureau\"\n");
        _processes.Enqueue(0);
        var integration = Create("/opt/qmm/QMM");

        await integration.ApplyAsync(new DesktopIntegrationState(MenuEntry: false, DesktopShortcut: true));

        var shortcut = Path.Combine(bureau, "quasimorph-mod-manager.desktop");
        await Assert.That(File.Exists(shortcut)).IsTrue();
        await Assert.That(File.Exists(DesktopShortcut)).IsFalse();
        await Assert.That(File.Exists(MenuEntry)).IsFalse();
        await Assert.That(_processes.Requests.Single().FileName).IsEqualTo("gio");
        await Assert.That(_processes.Requests.Single().Arguments).IsEquivalentTo(["set", shortcut, "metadata::trusted", "true"]);
    }

    [Test]
    public async Task WithoutGio_TheShortcutIsStillWritten()
    {
        _processes.EnqueueFailure(new System.ComponentModel.Win32Exception("No such file"));
        var integration = Create("/opt/qmm/QMM");

        await integration.ApplyAsync(new DesktopIntegrationState(MenuEntry: false, DesktopShortcut: true));

        await Assert.That(File.Exists(DesktopShortcut)).IsTrue();
    }

    [Test]
    public async Task WithoutADesktopFolder_TheShortcutFails()
    {
        Directory.Delete(Desktop);
        var integration = Create("/opt/qmm/QMM");

        await Assert.That(() => integration.ApplyAsync(new DesktopIntegrationState(false, true))).Throws<IOException>();
    }

    [Test]
    public async Task SwitchingEverythingOff_DeletesTheEntriesAndTheIcon()
    {
        _processes.Enqueue(0);
        var integration = Create("/opt/qmm/QMM");
        await integration.ApplyAsync(new DesktopIntegrationState(true, true));

        await integration.ApplyAsync(DesktopIntegrationState.None);

        await Assert.That(File.Exists(MenuEntry)).IsFalse();
        await Assert.That(File.Exists(DesktopShortcut)).IsFalse();
        await Assert.That(File.Exists(Icon)).IsFalse();
        await Assert.That(await integration.GetStateAsync()).IsEqualTo(DesktopIntegrationState.None);
    }

    [Test]
    public async Task AnEntryQmmDidNotWrite_IsNeitherReportedNorDeleted()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(MenuEntry)!);
        File.WriteAllText(MenuEntry, "[Desktop Entry]\nType=Application\nName=Hand-made\nExec=qmm\n");
        var integration = Create("/opt/qmm/QMM");

        await Assert.That(await integration.GetStateAsync()).IsEqualTo(DesktopIntegrationState.None);
        await integration.ApplyAsync(DesktopIntegrationState.None);

        await Assert.That(File.ReadAllText(MenuEntry)).Contains("Name=Hand-made");
    }

    [Test]
    public async Task RefreshPointsTheEntriesAtAMovedCopy()
    {
        await Create("/old/QMM").ApplyAsync(new DesktopIntegrationState(true, false));

        await Create("/new place/QMM").RefreshAsync();

        await Assert.That(File.ReadAllText(MenuEntry)).Contains("Exec=\"/new place/QMM\"\n");
    }

    [Test]
    public async Task RefreshCreatesNothing_WhenThereAreNoEntries()
    {
        await Create("/opt/qmm/QMM").RefreshAsync();

        await Assert.That(File.Exists(MenuEntry)).IsFalse();
        await Assert.That(File.Exists(Icon)).IsFalse();
    }

    private LinuxDesktopIntegration Create(string executable)
    {
        var icon = Substitute.For<IApplicationIcon>();
        icon.OpenPng().Returns(_ => new MemoryStream(IconBytes));
        return new LinuxDesktopIntegration(
            new FileSystem(),
            new RunningAppImage(_environment),
            new XdgDirectories(_environment),
            _processes,
            icon,
            new ApplicationExecutable(executable),
            new DesktopEntryFormatter(),
            NullLogger<LinuxDesktopIntegration>.Instance);
    }
}