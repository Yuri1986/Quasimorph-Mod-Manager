using System.IO.Abstractions;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.AppData.Abstractions;
using QMM.Core.DesktopIntegration.Models;
using QMM.Core.SelfRemoval.Models;
using QMM.Platform.Linux.SelfRemoval.Services;
using QMM.Tests.Common.DesktopIntegration.Services;
using QMM.Tests.Common.Host.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.Integration.SelfRemoval.WhenRemovingQmmOnLinux;

/// <summary>
/// The real Linux removal on a temp folder standing in for the home folder: the data folder and the AppImage are real
/// files; the desktop entries are faked (their own tests cover them).
/// </summary>
[ExcludeOn(OS.Windows)]
[UnsupportedOSPlatform("windows")]
public sealed class ForTempHome : IDisposable
{
    private readonly string _home = Directory.CreateTempSubdirectory("qmm-removal-").FullName;
    private readonly FakeDesktopIntegration _desktop = new() { IsAvailable = true, State = new DesktopIntegrationState(true, true) };
    private readonly FakeSystemEnvironment _environment = new();
    private readonly IAppDataPaths _paths = Substitute.For<IAppDataPaths>();
    private readonly IAppDataLocation _location = Substitute.For<IAppDataLocation>();

    public ForTempHome()
    {
        Directory.CreateDirectory(Path.Combine(DataFolder, "logs"));
        File.WriteAllText(Path.Combine(DataFolder, "settings.json"), "{}");
        File.WriteAllText(Path.Combine(DataFolder, "logs", "qmm-20261206T120000Z.log"), "log");
        Directory.CreateDirectory(Path.GetDirectoryName(AppImage)!);
        File.WriteAllText(AppImage, "AppImage");
        _paths.Root.Returns(DataFolder);
        _location.GetDefaultRoot().Returns(DataFolder);
    }

    private string DataFolder => Path.Combine(_home, ".local", "share", "quasimorph-mod-manager");

    private string AppImage => Path.Combine(_home, "Apps", "QMM.AppImage");

    public void Dispose() => Directory.Delete(_home, recursive: true);

    [Test]
    public async Task TheOptionsNameTheAppImageAndTheDataFolder()
    {
        _environment.WithVariable("APPIMAGE", AppImage);

        var options = Create().GetOptions();

        await Assert.That(options).IsEqualTo(new QmmRemovalOptions(QmmRemovalKind.InApp, AppImage, DataFolder, AppImage));
    }

    [Test]
    public async Task ForTheTarGz_TheExecutableFolderIsNamed_AndNoAppImage()
    {
        var options = Create().GetOptions();

        await Assert.That(options.AppImageFile).IsNull();
        await Assert.That(options.ApplicationLocation).IsEqualTo("/opt/qmm");
    }

    [Test]
    public async Task ByDefault_OnlyTheEntriesGo()
    {
        _environment.WithVariable("APPIMAGE", AppImage);

        await Create().RemoveAsync(QmmRemovalRequest.KeepData);

        await Assert.That(_desktop.Applied).IsEquivalentTo([DesktopIntegrationState.None]);
        await Assert.That(Directory.Exists(DataFolder)).IsTrue();
        await Assert.That(File.Exists(AppImage)).IsTrue();
    }

    [Test]
    public async Task AskedFor_TheDataAndTheAppImageGoToo()
    {
        _environment.WithVariable("APPIMAGE", AppImage);

        await Create().RemoveAsync(new QmmRemovalRequest(DeleteData: true, DeleteAppImage: true));

        await Assert.That(Directory.Exists(DataFolder)).IsFalse();
        await Assert.That(File.Exists(AppImage)).IsFalse();
    }

    [Test]
    public async Task ACustomDataFolderIsNeverDeleted()
    {
        var custom = Path.Combine(_home, "custom-data");
        Directory.CreateDirectory(custom);
        _paths.Root.Returns(custom);

        var removal = Create();
        await Assert.That(removal.GetOptions().DataFolder).IsNull();
        await removal.RemoveAsync(new QmmRemovalRequest(DeleteData: true, DeleteAppImage: false));

        await Assert.That(Directory.Exists(custom)).IsTrue();
        await Assert.That(Directory.Exists(DataFolder)).IsTrue();
    }

    [Test]
    public async Task WhenTheEntriesCantBeRemoved_NothingElseIsDeleted()
    {
        _environment.WithVariable("APPIMAGE", AppImage);
        _desktop.Failure = new UnauthorizedAccessException("Access denied.");

        await Assert.That(() => Create().RemoveAsync(new QmmRemovalRequest(true, true))).Throws<UnauthorizedAccessException>();
        await Assert.That(Directory.Exists(DataFolder)).IsTrue();
        await Assert.That(File.Exists(AppImage)).IsTrue();
    }

    private LinuxQmmRemoval Create() =>
        new(
            _desktop,
            new FileSystem(),
            _environment,
            new ApplicationExecutable("/opt/qmm/QMM"),
            _paths,
            _location,
            NullLogger<LinuxQmmRemoval>.Instance);
}