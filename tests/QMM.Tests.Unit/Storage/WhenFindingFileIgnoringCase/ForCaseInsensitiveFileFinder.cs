using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Storage.WhenFindingFileIgnoringCase;

public class ForCaseInsensitiveFileFinder
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly string _folder;

    public ForCaseInsensitiveFileFinder()
    {
        _folder = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-find");
        _fileSystem.Directory.CreateDirectory(_folder);
    }

    private CaseInsensitiveFileFinder Finder => new(_fileSystem);

    [Test]
    public async Task TheExactName_IsFound()
    {
        var path = Write("modmanifest.json");

        await Assert.That(Finder.Find(_folder, "modmanifest.json")).IsEqualTo(path);
    }

    [Test]
    public async Task ANameInOtherCase_IsFound()
    {
        var path = Write("ModManifest.JSON");

        // A file system that ignores case finds the file under the name asked for.
        await Assert.That(Finder.Find(_folder, "modmanifest.json")).IsEqualTo(path, StringComparison.OrdinalIgnoreCase);
    }

    [Test]
    public async Task AMissingFile_GivesNull()
    {
        Write("other.json");
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.Combine(_folder, "sub"));
        _fileSystem.File.WriteAllText(_fileSystem.Path.Combine(_folder, "sub", "modmanifest.json"), "{}");

        await Assert.That(Finder.Find(_folder, "modmanifest.json")).IsNull();
    }

    private string Write(string name)
    {
        var path = _fileSystem.Path.Combine(_folder, name);
        _fileSystem.File.WriteAllText(path, "{}");
        return path;
    }
}