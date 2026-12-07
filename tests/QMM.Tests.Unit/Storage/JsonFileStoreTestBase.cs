using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Storage;

/// <summary>
/// Shared setup for the JSON store tests: an in-memory file system, a fixed clock and a target file path.
/// </summary>
public abstract class JsonFileStoreTestBase
{
    /// <summary>
    /// The suffix a corrupt file gets at <see cref="FakeClock.DefaultStart" />.
    /// </summary>
    protected const string CorruptSuffix = ".corrupt-20260102T030405Z";

    protected JsonFileStoreTestBase()
    {
        Folder = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm");
        FilePath = FileSystem.Path.Combine(Folder, "state.json");
    }

    protected FakeFileSystem FileSystem { get; } = new();

    protected FakeClock Clock { get; } = new();

    protected string Folder { get; }

    protected string FilePath { get; }

    protected JsonFileStore<T> Store<T>(params IJsonFileMigration<T>[] migrations)
        where T : class => new(FileSystem, Clock, new AtomicFileWriter(FileSystem), new FreePathFinder(FileSystem), migrations, NullLogger<JsonFileStore<T>>.Instance);

    protected JsonFileStore<T> Store<T>(ILogger<JsonFileStore<T>> logger)
        where T : class => new(FileSystem, Clock, new AtomicFileWriter(FileSystem), new FreePathFinder(FileSystem), [], logger);

    protected void WriteFile(string content)
    {
        FileSystem.Directory.CreateDirectory(Folder);
        FileSystem.File.WriteAllText(FilePath, content);
    }

    protected string ReadFile() => FileSystem.File.ReadAllText(FilePath);

    protected string[] FilesInFolder() => FileSystem.Directory.GetFiles(Folder);
}