using QMM.Core.Archives.Exceptions;
using QMM.Core.Archives.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Archives.WhenResolvingEntryPath;

/// <summary>
/// Spec "From archive": zip-slip protection.
/// </summary>
public class ForUnsafeNames
{
    private readonly FakeFileSystem _fileSystem = new();

    private string Destination => _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "staging", "abc");

    [Test]
    [Arguments("../evil.txt")]
    [Arguments("mod/../../evil.txt")]
    [Arguments("..\\evil.txt")]
    [Arguments("/etc/evil.txt")]
    [Arguments("\\evil.txt")]
    [Arguments("C:/evil.txt")]
    [Arguments("mod/file.txt:stream")]
    [Arguments("")]
    public async Task IsRejected(string entryName)
    {
        var resolver = new ArchiveEntryPathResolver(_fileSystem, new PathContainment(_fileSystem, new FixedAppDataLocation("unused")));

        var exception = await Assert.ThrowsAsync<ArchiveExtractionException>(() =>
            Task.FromResult(resolver.Resolve(Destination, entryName)));

        await Assert.That(exception!.Message).StartsWith("The archive was rejected");
    }

    [Test]
    public async Task ANameThatOnlyMatchesByTheOsCaseRule_IsRejected()
    {
        // Even where the OS ignores case, the zip-slip check stays exact.
        var location = new FixedAppDataLocation("unused") { PathComparison = StringComparison.OrdinalIgnoreCase };
        var resolver = new ArchiveEntryPathResolver(_fileSystem, new PathContainment(_fileSystem, location));

        var exception = await Assert.ThrowsAsync<ArchiveExtractionException>(() =>
            Task.FromResult(resolver.Resolve(Destination, "../ABC/evil.txt")));

        await Assert.That(exception!.Message).StartsWith("The archive was rejected");
    }
}