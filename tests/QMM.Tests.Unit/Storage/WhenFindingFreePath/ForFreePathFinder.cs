using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Storage.WhenFindingFreePath;

public class ForFreePathFinder
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly string _folder;

    public ForFreePathFinder()
    {
        _folder = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-free");
        _fileSystem.Directory.CreateDirectory(_folder);
    }

    [Test]
    public async Task TheFirstPath_IsUsedWhenFree()
    {
        var path = new FreePathFinder(_fileSystem).Find(Candidate);

        await Assert.That(path).IsEqualTo(Candidate(0));
    }

    [Test]
    public async Task PathsTakenByAFileOrAFolder_AreSkipped()
    {
        _fileSystem.File.WriteAllText(Candidate(0), "taken");
        _fileSystem.Directory.CreateDirectory(Candidate(1));

        var path = new FreePathFinder(_fileSystem).Find(Candidate);

        await Assert.That(path).IsEqualTo(Candidate(2));
    }

    [Test]
    public async Task ASequenceThatNeverChanges_GivesUpWithAnIOException()
    {
        _fileSystem.File.WriteAllText(Candidate(0), "taken");

        var exception = await Assert.That(() => new FreePathFinder(_fileSystem).Find(_ => Candidate(0))).Throws<IOException>();

        await Assert.That(exception!.Message).Contains(Candidate(0));
    }

    private string Candidate(int attempt) =>
        _fileSystem.Path.Combine(_folder, attempt == 0 ? "stamp" : $"stamp_{attempt}");
}