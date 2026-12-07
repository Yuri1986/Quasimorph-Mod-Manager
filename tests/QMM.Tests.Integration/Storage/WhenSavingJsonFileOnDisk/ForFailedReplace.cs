using System.IO.Abstractions;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Integration.Storage.WhenSavingJsonFileOnDisk;

public class ForFailedReplace : OnDiskStoreTestBase
{
    [Test]
    public async Task KeepsThePreviousFile_AndRemovesTheTemporaryFile()
    {
        await Store.SaveAsync(FilePath, new DiskDocument("Old"));
        var previous = await File.ReadAllTextAsync(FilePath);
        var fileSystem = new FailingFileSystem();
        var failingStore = new JsonFileStore<DiskDocument>(
            fileSystem, new FakeClock(), new AtomicFileWriter(fileSystem), new FreePathFinder(fileSystem), [], NullLogger<JsonFileStore<DiskDocument>>.Instance);

        await Assert.That(() => failingStore.SaveAsync(FilePath, new DiskDocument("New"))).Throws<IOException>();

        await Assert.That(await File.ReadAllTextAsync(FilePath)).IsEqualTo(previous);
        await Assert.That(Directory.GetFiles(Folder)).IsEquivalentTo([FilePath]);
    }

    /// <summary>
    /// The real file system, except that replacing a file fails: the temporary file has been written to disk, then
    /// the process "crashes" before the old file is replaced.
    /// </summary>
    private sealed class FailingFileSystem : FileSystem
    {
        public FailingFileSystem()
        {
            File = new MoveFailingFile(this);
        }

        public override IFile File { get; }

        private sealed class MoveFailingFile : FileWrapper
        {
            public MoveFailingFile(IFileSystem fileSystem)
                : base(fileSystem)
            {
            }

            public override void Move(string sourceFileName, string destFileName, bool overwrite) =>
                throw new IOException("Simulated crash while replacing the file.");
        }
    }
}