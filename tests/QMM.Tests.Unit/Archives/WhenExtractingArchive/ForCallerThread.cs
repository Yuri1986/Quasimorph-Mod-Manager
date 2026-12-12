using QMM.Tests.Common.Import.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Archives.WhenExtractingArchive;

/// <summary>
/// Opening a zip and writing its files are synchronous file work, which mustn't run on the caller's (UI) thread.
/// </summary>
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

    private string Root => _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-extract");

    public void Dispose() => _gate.Dispose();

    [Test]
    public async Task AZipIsExtractedOffTheCallersThread()
    {
        var fixture = new ImportFixture(_fileSystem, Root);
        var archive = fixture.WriteArchive("ModA.zip", new TestArchive().Mod("ModA", "ModA").ToZip());
        var destination = _fileSystem.Path.Combine(Root, "extracted");

        var returned = await _gate.ReturnsWhileClosedAsync(() => fixture.Extractor.ExtractAsync(archive, destination));

        await Assert.That(returned).IsTrue();
        await Assert.That(_fileSystem.Directory.EnumerateFiles(destination, "*", SearchOption.AllDirectories)).IsNotEmpty();
    }
}