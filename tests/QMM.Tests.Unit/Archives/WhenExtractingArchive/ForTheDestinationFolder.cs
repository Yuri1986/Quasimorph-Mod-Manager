using QMM.Tests.Common.Import.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Archives.WhenExtractingArchive;

/// <summary>
/// The destination folder is created on the thread pool with the rest of the extraction (a slow drive must not block
/// the UI thread), and an error creating it reaches the caller unchanged.
/// </summary>
public sealed class ForTheDestinationFolder : IDisposable
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly BlockingGate _gate = new();

    private string Root => _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-extract");

    private string Destination => _fileSystem.Path.Combine(Root, "staging", "abc");

    public void Dispose() => _gate.Dispose();

    [Test]
    public async Task ItIsCreatedOffTheCallersThread()
    {
        var fixture = new ImportFixture(_fileSystem, Root);
        var archive = fixture.WriteArchive("Pack.zip", new TestArchive().Mod("ModA", "ModA").ToZip());
        _fileSystem.BeforeCreateDirectory = path =>
        {
            if (string.Equals(path, Destination, StringComparison.Ordinal))
            {
                _gate.Wait();
            }
        };

        var returned = await _gate.ReturnsWhileClosedAsync(() => fixture.Extractor.ExtractAsync(archive, Destination));

        await Assert.That(returned).IsTrue();
        await Assert.That(_fileSystem.Directory.Exists(_fileSystem.Path.Combine(Destination, "ModA"))).IsTrue();
    }

    [Test]
    public async Task AnErrorCreatingIt_ReachesTheCallerUnchanged()
    {
        var fixture = new ImportFixture(_fileSystem, Root);
        var archive = fixture.WriteArchive("Pack.zip", new TestArchive().Mod("ModA", "ModA").ToZip());
        _fileSystem.BeforeCreateDirectory = path =>
        {
            if (string.Equals(path, Destination, StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException("denied");
            }
        };

        await Assert.That(() => fixture.Extractor.ExtractAsync(archive, Destination)).ThrowsExactly<UnauthorizedAccessException>();
    }
}