using QMM.Core.Archives.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Archives.WhenResolvingEntryPath;

/// <summary>
/// Which single file or folder names come back from extraction as themselves (used by the backup writer).
/// </summary>
public class ForSingleNames
{
    private readonly FakeFileSystem _fileSystem = new();

    private ArchiveEntryPathResolver Resolver => new(_fileSystem, new PathContainment(_fileSystem, new FixedAppDataLocation("unused")));

    [Test]
    [Arguments("Mod.dll")]
    [Arguments("3469678797 Mod Configuration Menu")]
    [Arguments("..hidden")]
    public async Task AnOrdinaryName_IsExtractedAsItself(string name)
    {
        await Assert.That(Resolver.IsExtractedAsItself(name)).IsTrue();
    }

    [Test]
    [Arguments("")]
    [Arguments(".")]
    [Arguments("..")]
    [Arguments("a:b")]
    [Arguments("a\\b")]
    [Arguments("a/b")]
    [Arguments("a\0b")]
    public async Task ANameExtractionRefusesOrSplits_IsNot(string name)
    {
        await Assert.That(Resolver.IsExtractedAsItself(name)).IsFalse();
    }
}