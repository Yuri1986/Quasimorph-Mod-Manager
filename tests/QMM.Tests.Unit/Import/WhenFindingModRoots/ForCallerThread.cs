using QMM.Core.Import.Services;
using QMM.Core.Library.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Import.WhenFindingModRoots;

public sealed class ForCallerThread : IDisposable
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly BlockingGate _gate = new();

    public void Dispose() => _gate.Dispose();

    [Test]
    public async Task ListingFoldersRunsOffTheCallersThread()
    {
        var top = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "staging", "abc");
        _fileSystem.AddFile(_fileSystem.Path.Combine(top, "ModA", "modmanifest.json"), """{ "UniqueModName": "ModA" }""");
        _fileSystem.EnumerateDirectoriesFault = _ =>
        {
            _gate.Wait();
            return null;
        };
        var finder = new ModRootFinder(
            _fileSystem,
            new ModManifestReader(_fileSystem, new CaseInsensitiveFileFinder(_fileSystem), new ModManifestParser()));
        IReadOnlyList<Core.Import.Models.FoundModRoot> roots = [];

        var returned = await _gate.ReturnsWhileClosedAsync(async () => roots = await finder.FindAsync(top));

        await Assert.That(returned).IsTrue();
        await Assert.That(roots.Select(root => root.UniqueModName!)).IsEquivalentTo(["ModA"]);
    }
}