using QMM.Tests.Common.Import.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Import.WhenPreparingImport;

// Checking and copying a folder are synchronous file work, which mustn't run on the caller's (UI)
// thread.
public sealed class ForCallerThread : IDisposable
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly BlockingGate _gate = new();

    public ForCallerThread()
    {
        _fileSystem.CreateFault = _ =>
        {
            _gate.Wait();
            return null;
        };
    }

    private string Root => _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-import");

    public void Dispose() => _gate.Dispose();

    [Test]
    public async Task AFolderIsCopiedOffTheCallersThread()
    {
        var fixture = new ImportFixture(_fileSystem, Root);
        var folder = _fileSystem.Path.Combine(Root, "unpacked", "ModA");
        _fileSystem.AddFile(_fileSystem.Path.Combine(folder, "modmanifest.json"), """{ "UniqueModName": "ModA" }""");

        var returned = await _gate.ReturnsWhileClosedAsync(() => fixture.Preparer.PrepareFolderAsync(folder));

        await Assert.That(returned).IsTrue();
        await Assert.That(_gate.Waits).IsGreaterThan(0);
    }

    [Test]
    public async Task ADroppedFolderIsCheckedAndCopiedOffTheCallersThread()
    {
        var fixture = new ImportFixture(_fileSystem, Root);
        var folder = _fileSystem.Path.Combine(Root, "unpacked", "ModA");
        _fileSystem.AddFile(_fileSystem.Path.Combine(folder, "modmanifest.json"), """{ "UniqueModName": "ModA" }""");

        var returned = await _gate.ReturnsWhileClosedAsync(() => fixture.Preparer.PrepareAsync(folder));

        await Assert.That(returned).IsTrue();
        await Assert.That(_gate.Waits).IsGreaterThan(0);
    }
}