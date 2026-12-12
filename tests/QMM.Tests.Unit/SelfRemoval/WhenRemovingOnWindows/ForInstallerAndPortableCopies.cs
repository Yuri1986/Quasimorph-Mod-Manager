using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Installer.Abstractions;
using QMM.Core.Installer.Models;
using QMM.Core.Processes.Exceptions;
using QMM.Core.SelfRemoval.Models;
using QMM.Platform.Windows.SelfRemoval.Services;
using QMM.Tests.Common.Processes.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.SelfRemoval.WhenRemovingOnWindows;

// The Windows removal only uses abstractions, so it runs on every OS with fakes.
public class ForInstallerAndPortableCopies
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly IInstalledCopy _installed = Substitute.For<IInstalledCopy>();
    private readonly FakeProcessStarter _processes = new();
    private readonly IAppDataPaths _paths = Substitute.For<IAppDataPaths>();
    private readonly string _root;
    private readonly string _dataFolder;

    public ForInstallerAndPortableCopies()
    {
        _root = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-removal");
        _dataFolder = _fileSystem.Path.Combine(_root, "QuasimorphModManager");
        _paths.Root.Returns(_dataFolder);
        _paths.DefaultRoot.Returns(_dataFolder);
    }

    private string InstallFolder => _fileSystem.Path.Combine(_root, "Quasimorph Mod Manager");

    private string Uninstaller => _fileSystem.Path.Combine(InstallFolder, "unins000.exe");

    [Test]
    public async Task AnInstalledCopyIsRemovedByItsUninstaller()
    {
        InstallWithUninstaller();

        var options = Create(_fileSystem.Path.Combine(InstallFolder, "current")).GetOptions();

        await Assert.That(options).IsEqualTo(new QmmRemovalOptions(QmmRemovalKind.Uninstaller, InstallFolder, _dataFolder, null));
    }

    [Test]
    public async Task RemoveStartsTheUninstallerWithoutWaitingForIt()
    {
        InstallWithUninstaller();
        _processes.EnqueueRunning();

        await Create(_fileSystem.Path.Combine(InstallFolder, "current")).RemoveAsync(QmmRemovalRequest.KeepData);

        await Assert.That(_processes.Requests.Single().FileName).IsEqualTo(Uninstaller);
        await Assert.That(_processes.Requests.Single().Arguments).IsEmpty();
        await Assert.That(_processes.Started.Single().IsDisposed).IsTrue();
    }

    [Test]
    public async Task AFailedStartIsAnIOException()
    {
        InstallWithUninstaller();
        _processes.EnqueueFailure(new ProcessStartException("Couldn't start unins000.exe: missing", new IOException()));

        await Assert.That(() => Create(_fileSystem.Path.Combine(InstallFolder, "current")).RemoveAsync(QmmRemovalRequest.KeepData))
            .Throws<IOException>();
    }

    [Test]
    public async Task AnUninstallEntryGoneBeforeRemoveIsAnIOException()
    {
        // Review PA-A2: returning quietly read as "started", and QMM closed although nothing was removed.
        _installed.Find().Returns((InstalledCopyInfo?)null);

        await Assert.That(() => Create(_fileSystem.Path.Combine(InstallFolder, "current")).RemoveAsync(QmmRemovalRequest.KeepData))
            .Throws<IOException>();
        await Assert.That(_processes.Requests).IsEmpty();
    }

    [Test]
    public async Task AnUninstallerFileGoneBeforeRemoveIsAnIOException()
    {
        _installed.Find().Returns(new InstalledCopyInfo(InstallFolder, Uninstaller));

        await Assert.That(() => Create(_fileSystem.Path.Combine(InstallFolder, "current")).RemoveAsync(QmmRemovalRequest.KeepData))
            .Throws<IOException>();
        await Assert.That(_processes.Requests).IsEmpty();
    }

    [Test]
    public async Task AMissingUninstallerMeansNotInstalled()
    {
        _installed.Find().Returns(new InstalledCopyInfo(InstallFolder, Uninstaller));

        var options = Create(_fileSystem.Path.Combine(InstallFolder, "current")).GetOptions();

        await Assert.That(options.Kind).IsEqualTo(QmmRemovalKind.NotInstalled);
    }

    [Test]
    public async Task APortableCopyNamesTheFolderWithUpdateExe()
    {
        var portable = _fileSystem.Path.Combine(_root, "Portable QMM");
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.Combine(portable, "current"));
        _fileSystem.File.WriteAllText(_fileSystem.Path.Combine(portable, "Update.exe"), string.Empty);

        var options = Create(_fileSystem.Path.Combine(portable, "current")).GetOptions();

        await Assert.That(options).IsEqualTo(new QmmRemovalOptions(QmmRemovalKind.NotInstalled, portable, _dataFolder, null));
    }

    [Test]
    public async Task ACustomDataFolderIsNotOffered()
    {
        _paths.Root.Returns(_fileSystem.Path.Combine(_root, "custom"));
        _paths.DefaultRoot.Returns((string?)null);

        await Assert.That(Create(_root).GetOptions().DataFolder).IsNull();
    }

    private void InstallWithUninstaller()
    {
        _fileSystem.Directory.CreateDirectory(InstallFolder);
        _fileSystem.File.WriteAllText(Uninstaller, string.Empty);
        _installed.Find().Returns(new InstalledCopyInfo(InstallFolder, Uninstaller));
    }

    private WindowsQmmRemoval Create(string executableFolder) =>
        new(_installed, _processes, _fileSystem, new ApplicationFolder(executableFolder), _paths, NullLogger<WindowsQmmRemoval>.Instance);
}