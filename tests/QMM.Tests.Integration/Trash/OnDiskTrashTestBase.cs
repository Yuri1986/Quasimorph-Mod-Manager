using System.IO.Abstractions;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.AppData.Models;
using QMM.Core.AppData.Services;
using QMM.Core.Storage.Services;
using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Integration.Trash;

/// <summary>
/// A real temp folder with a mods folder and an <c>&lt;AppData&gt;</c> folder; deleted after each test.
/// </summary>
public abstract class OnDiskTrashTestBase : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("qmm-it-trash-");

    protected OnDiskTrashTestBase()
    {
        Paths = new AppDataPaths(FileSystem, new AppDataOptions(Path.Combine(Root, "appdata")), new FixedAppDataLocation(Root), new PathContainment(new FileSystem(), new FixedAppDataLocation(Root)));
    }

    protected FileSystem FileSystem { get; } = new();

    protected string Root => _root.FullName;

    protected AppDataPaths Paths { get; }

    protected AppDataTrashFallback Fallback => new(FileSystem, new FakeClock(), Paths, new FreePathFinder(FileSystem), new FolderCopier(FileSystem, new LimitedStreamCopier(FileSystem), NullLogger<FolderCopier>.Instance), NullLogger<AppDataTrashFallback>.Instance);

    protected TrashWithFallback Trash(params ISystemTrash[] systemTrashes) => new(systemTrashes, Fallback, FileSystem, NullLogger<TrashWithFallback>.Instance);

    /// <summary>
    /// Creates <c>mods/&lt;name&gt;</c> with a manifest and a nested file, and returns its path.
    /// </summary>
    protected string CreateModFolder(string name)
    {
        var folder = Path.Combine(Root, "mods", name);
        Directory.CreateDirectory(Path.Combine(folder, "data"));
        File.WriteAllText(Path.Combine(folder, "modmanifest.json"), "{}");
        File.WriteAllText(Path.Combine(folder, "data", "items.txt"), "items");
        return folder;
    }

    public void Dispose()
    {
        _root.Delete(recursive: true);
        GC.SuppressFinalize(this);
    }
}