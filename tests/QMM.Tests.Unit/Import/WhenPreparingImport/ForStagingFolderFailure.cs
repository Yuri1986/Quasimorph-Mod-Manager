using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.Import.Abstractions;
using QMM.Core.Import.Exceptions;
using QMM.Core.Import.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Import.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Import.WhenPreparingImport;

/// <summary>
/// The <c>&lt;AppData&gt;/staging/&lt;guid&gt;</c> folder can't be created (disk full, no access): the contract's
/// <see cref="ModImportException" />, not a raw I/O error.
/// </summary>
public class ForStagingFolderFailure
{
    private readonly FakeFileSystem _fileSystem = new();
    private readonly ImportFixture _fixture;
    private readonly IStagingArea _staging = Substitute.For<IStagingArea>();
    private readonly ImportPreparer _preparer;

    public ForStagingFolderFailure()
    {
        _fixture = new ImportFixture(_fileSystem, _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-import"));
        _preparer = new ImportPreparer(
            _fileSystem,
            _fixture.Extractor,
            _staging,
            _fixture.RootFinder,
            _fixture.Clock,
            new FolderCopier(_fileSystem, new LimitedStreamCopier(_fileSystem), NullLogger<FolderCopier>.Instance),
            new PathContainment(_fileSystem, new FixedAppDataLocation(_fixture.Root)),
            _fixture.Limits,
            _fixture.BackupReader,
            NullLogger<ImportPreparer>.Instance);
    }

    [Test]
    [Arguments(typeof(IOException))]
    [Arguments(typeof(UnauthorizedAccessException))]
    public async Task AnArchive_FailsAsAnImportError_KeepingTheCause(Type failure)
    {
        var cause = (Exception)Activator.CreateInstance(failure, "No room.")!;
        _staging.CreateFolder().Throws(cause);
        var path = _fixture.WriteArchive("Pack.zip", new TestArchive().Mod("ModA", "ModA").ToZip());

        var exception = await Assert.ThrowsAsync<ModImportException>(() => _preparer.PrepareArchiveAsync(path));

        await Assert.That(exception!.Message).IsEqualTo("Pack.zip couldn't be imported: No room.");
        await Assert.That(exception.InnerException).IsSameReferenceAs(cause);
        await _staging.DidNotReceiveWithAnyArgs().DeleteFolderAsync(default!);
    }
}