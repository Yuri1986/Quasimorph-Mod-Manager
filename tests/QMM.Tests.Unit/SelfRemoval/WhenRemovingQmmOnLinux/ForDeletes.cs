using System.Runtime.Versioning;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.AppData.Abstractions;
using QMM.Core.DesktopIntegration.Models;
using QMM.Core.SelfRemoval.Exceptions;
using QMM.Core.SelfRemoval.Models;
using QMM.Platform.Linux.Host.Services;
using QMM.Platform.Linux.SelfRemoval.Services;
using QMM.Tests.Common.DesktopIntegration.Services;
using QMM.Tests.Common.Host.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Threading.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.Unit.SelfRemoval.WhenRemovingQmmOnLinux;

[ExcludeOn(OS.Windows)]
[UnsupportedOSPlatform("windows")]
public sealed class ForDeletes : IDisposable
{
    private const string DataFolder = "/home/u/.local/share/quasimorph-mod-manager";
    private const string AppImage = "/home/u/Apps/QMM.AppImage";

    private readonly FakeFileSystem _fileSystem = new();
    private readonly FakeDesktopIntegration _desktop = new() { IsAvailable = true, State = new DesktopIntegrationState(true, true) };
    private readonly FakeSystemEnvironment _environment = new();
    private readonly IAppDataPaths _paths = Substitute.For<IAppDataPaths>();
    private readonly BlockingGate _gate = new();

    public ForDeletes()
    {
        _fileSystem.AddFile(Path.Combine(DataFolder, "settings.json"), "{}");
        _fileSystem.AddFile(AppImage, "AppImage");
        _environment.WithVariable("APPIMAGE", AppImage);
        _paths.Root.Returns(DataFolder);
        _paths.DefaultRoot.Returns(DataFolder);
    }

    public void Dispose() => _gate.Dispose();

    [Test]
    public async Task TheDataFolderIsDeletedOffTheCallersThread()
    {
        _fileSystem.DirectoryDeleteFault = _ =>
        {
            _gate.Wait();
            return null;
        };

        var returned = await _gate.ReturnsWhileClosedAsync(() => Create().RemoveAsync(new QmmRemovalRequest(true, false)));

        await Assert.That(returned).IsTrue();
        await Assert.That(_fileSystem.Directory.Exists(DataFolder)).IsFalse();
    }

    [Test]
    public async Task AFailedDataDelete_StillDeletesTheAppImage_AndNamesWhatRemains()
    {
        _fileSystem.DirectoryDeleteFault = _ => new IOException("The folder is busy.");

        var exception = await Assert.That(() => Create().RemoveAsync(new QmmRemovalRequest(true, true)))
            .Throws<QmmRemovalIncompleteException>();

        await Assert.That(exception!.Message).IsEqualTo(
            "QMM's desktop entries are gone, but not everything could be deleted (The folder is busy.). "
            + $"Delete what remains yourself:\n{DataFolder}");
        await Assert.That(_desktop.Applied).IsEquivalentTo([DesktopIntegrationState.None]);
        await Assert.That(_fileSystem.File.Exists(AppImage)).IsFalse();
    }

    [Test]
    public async Task WhenBothDeletesFail_BothAreNamed()
    {
        _fileSystem.DirectoryDeleteFault = _ => new IOException("The folder is busy.");
        _fileSystem.DeleteFault = _ => new UnauthorizedAccessException("Access denied.");

        var exception = await Assert.That(() => Create().RemoveAsync(new QmmRemovalRequest(true, true)))
            .Throws<QmmRemovalIncompleteException>();

        await Assert.That(exception!.Message).EndsWith($"yourself:\n{DataFolder}\n{AppImage}");
    }

    [Test]
    public async Task ACancelledRemoval_DeletesNothingAfterTheEntries()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.That(() => Create().RemoveAsync(new QmmRemovalRequest(true, true), cancellation.Token))
            .Throws<OperationCanceledException>();

        await Assert.That(_fileSystem.Directory.Exists(DataFolder)).IsTrue();
        await Assert.That(_fileSystem.File.Exists(AppImage)).IsTrue();
    }

    private LinuxQmmRemoval Create() =>
        new(
            _desktop,
            _fileSystem,
            new RunningAppImage(_environment),
            new ApplicationExecutable("/opt/qmm/QMM"),
            _paths,
            NullLogger<LinuxQmmRemoval>.Instance);
}