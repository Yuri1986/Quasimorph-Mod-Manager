using QMM.Core.Archives.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Archives.WhenResolvingEntryPath;

public class ForSafeNames
{
    private readonly FakeFileSystem _fileSystem = new();

    private string Destination => _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "staging", "abc");

    // The expected path is given relative to the destination, with "/" between its folders ("" is the destination).
    [Test]
    [Arguments("MyMod/data/items.txt", "MyMod/data/items.txt")]
    [Arguments("MyMod\\MyMod.dll", "MyMod/MyMod.dll")]
    [Arguments("./MyMod/../Other/file.txt", "Other/file.txt")]
    [Arguments("./", "")]
    public async Task ResolvesUnderTheDestination(string entryName, string expected)
    {
        var resolver = new ArchiveEntryPathResolver(_fileSystem, new PathContainment(_fileSystem, new FixedAppDataLocation("unused")));

        var path = resolver.Resolve(Destination, entryName);

        await Assert.That(path).IsEqualTo(
            _fileSystem.Path.Combine([Destination, .. expected.Split('/', StringSplitOptions.RemoveEmptyEntries)]));
    }
}