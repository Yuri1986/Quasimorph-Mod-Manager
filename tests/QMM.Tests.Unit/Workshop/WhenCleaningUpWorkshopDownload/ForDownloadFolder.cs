using QMM.Core.Library.Models;
using QMM.Core.Storage.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Workshop.WhenCleaningUpWorkshopDownload;

public sealed class ForDownloadFolder : IDisposable
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly BlockingGate _gate = new();
    private readonly string _steamCmd;
    private readonly string _download;

    public ForDownloadFolder()
    {
        _steamCmd = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-unit", "steamcmd");
        _download = _fileSystem.Path.Combine(_steamCmd, "steamapps", "workshop", "content", "2059170", "3348894966");
        _fileSystem.AddFile(_fileSystem.Path.Combine(_download, "modmanifest.json"), "{}");
    }

    public void Dispose() => _gate.Dispose();

    [Test]
    public async Task TheDownloadIsDeletedOffTheCallersThread()
    {
        _fileSystem.DirectoryDeleteFault = _ =>
        {
            _gate.Wait();
            return null;
        };

        var returned = await _gate.ReturnsWhileClosedAsync(() => Create(_steamCmd).CleanUpAsync(CancellationToken.None));

        await Assert.That(returned).IsTrue();
        await Assert.That(_fileSystem.Directory.Exists(_download)).IsFalse();
    }

    [Test]
    public async Task ACancelledCleanUp_DeletesNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.That(() => Create(_steamCmd).CleanUpAsync(cancellation.Token)).Throws<OperationCanceledException>();

        await Assert.That(_fileSystem.Directory.Exists(_download)).IsTrue();
    }

    [Test]
    public async Task ADownloadOutsideTheSteamCmdFolder_IsKept()
    {
        var other = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-unit", "steamcmd-other");

        await Create(other).CleanUpAsync(CancellationToken.None);

        await Assert.That(_fileSystem.Directory.Exists(_download)).IsTrue();
    }

    [Test]
    public async Task TheSteamCmdFolderItself_IsKept()
    {
        await new WorkshopItemSource(_fileSystem, Containment, new WorkshopModSource(3348894966), _steamCmd, "Double Backpack Size", null, "3348894966", _steamCmd)
            .CleanUpAsync(CancellationToken.None);

        await Assert.That(_fileSystem.Directory.Exists(_download)).IsTrue();
    }

    private PathContainment Containment => new(_fileSystem, new FixedAppDataLocation("unused"));

    private WorkshopItemSource Create(string steamCmdFolder) =>
        new(_fileSystem, Containment, new WorkshopModSource(3348894966), _download, "Double Backpack Size", null, "3348894966 Double Backpack Size", steamCmdFolder);
}