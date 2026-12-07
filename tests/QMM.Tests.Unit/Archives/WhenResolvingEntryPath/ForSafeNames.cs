using QMM.Core.Archives.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Archives.WhenResolvingEntryPath;

public class ForSafeNames
{
    private readonly FakeFileSystem _fileSystem = new();

    private string Destination => _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "staging", "abc");

    [Test]
    public async Task NestedFile_ResolvesUnderTheDestination()
    {
        var path = new ArchiveEntryPathResolver(_fileSystem, new PathContainment(_fileSystem, new FixedAppDataLocation("unused"))).Resolve(Destination, "MyMod/data/items.txt");

        await Assert.That(path).IsEqualTo(_fileSystem.Path.Combine(Destination, "MyMod", "data", "items.txt"));
    }

    [Test]
    public async Task BackslashSeparators_AreFolders()
    {
        var path = new ArchiveEntryPathResolver(_fileSystem, new PathContainment(_fileSystem, new FixedAppDataLocation("unused"))).Resolve(Destination, "MyMod\\MyMod.dll");

        await Assert.That(path).IsEqualTo(_fileSystem.Path.Combine(Destination, "MyMod", "MyMod.dll"));
    }

    [Test]
    public async Task DotSegmentsThatStayInside_AreAllowed()
    {
        var path = new ArchiveEntryPathResolver(_fileSystem, new PathContainment(_fileSystem, new FixedAppDataLocation("unused"))).Resolve(Destination, "./MyMod/../Other/file.txt");

        await Assert.That(path).IsEqualTo(_fileSystem.Path.Combine(Destination, "Other", "file.txt"));
    }

    [Test]
    public async Task CurrentFolderEntry_IsTheDestination()
    {
        var path = new ArchiveEntryPathResolver(_fileSystem, new PathContainment(_fileSystem, new FixedAppDataLocation("unused"))).Resolve(Destination, "./");

        await Assert.That(path).IsEqualTo(Destination);
    }
}