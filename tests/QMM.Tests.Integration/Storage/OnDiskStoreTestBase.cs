using System.IO.Abstractions;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Integration.Storage;

/// <summary>
/// A real temp folder and a JSON store on the real file system; the folder is deleted after each test.
/// </summary>
public abstract class OnDiskStoreTestBase : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("qmm-it-store-");

    protected JsonFileStore<DiskDocument> Store { get; } =
        new(new FileSystem(), new FakeClock(), new AtomicFileWriter(new FileSystem()), new FreePathFinder(new FileSystem()), [], NullLogger<JsonFileStore<DiskDocument>>.Instance);

    protected string Folder => Path.Combine(_root.FullName, "data");

    protected string FilePath => Path.Combine(Folder, "state.json");

    public void Dispose()
    {
        _root.Delete(recursive: true);
        GC.SuppressFinalize(this);
    }
}