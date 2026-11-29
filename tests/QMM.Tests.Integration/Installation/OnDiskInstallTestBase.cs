using QMM.Tests.Common.Installation.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Integration.Installation;

/// <summary>
/// The real install pipeline on a real temp folder whose folder moves can be made to fail; deleted after each test.
/// </summary>
public abstract class OnDiskInstallTestBase : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("qmm-it-install-");

    protected OnDiskInstallTestBase()
    {
        Pipeline = new InstallPipeline(FileSystem, _root.FullName);
    }

    protected FaultInjectingFileSystem FileSystem { get; } = new();

    protected InstallPipeline Pipeline { get; }

    protected string ModPath(string folder) => Path.Combine(Pipeline.ModsFolder, folder);

    protected string ModFile(string folder, string file) => Path.Combine(Pipeline.ModsFolder, folder, file);

    protected IEnumerable<string> ModsFolderEntries() =>
        Directory.EnumerateFileSystemEntries(Pipeline.ModsFolder).Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal);

    public void Dispose()
    {
        Pipeline.Dispose();
        _root.Delete(recursive: true);
        GC.SuppressFinalize(this);
    }
}