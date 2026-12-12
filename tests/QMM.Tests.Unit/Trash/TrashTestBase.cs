using System.IO.Abstractions;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using QMM.Core.AppData.Models;
using QMM.Core.AppData.Services;
using QMM.Core.Storage.Services;
using QMM.Core.Trash.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Trash;

/// <summary>
/// Shared setup for the trash tests: an in-memory file system with a mods folder and an <c>&lt;AppData&gt;</c> folder.
/// </summary>
public abstract class TrashTestBase
{
    /// <summary>
    /// The fallback folder name at <see cref="FakeClock.DefaultStart" />.
    /// </summary>
    protected const string DefaultStamp = "20260102T030405000Z";

    protected TrashTestBase()
    {
        Root = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-trash");
        ModsFolder = FileSystem.Path.Combine(Root, "mods");
        Paths = new AppDataPaths(
            FileSystem,
            new AppDataOptions(FileSystem.Path.Combine(Root, "appdata")),
            new FixedAppDataLocation(Root), new PathContainment(new FileSystem(), new FixedAppDataLocation(Root)));
        FileSystem.Directory.CreateDirectory(ModsFolder);
    }

    protected FakeFileSystem FileSystem { get; } = new();

    protected FakeClock Clock { get; } = new();

    protected string Root { get; }

    protected string ModsFolder { get; }

    protected AppDataPaths Paths { get; }

    protected AppDataTrashFallback Fallback => new(FileSystem, Clock, Paths, new FreePathFinder(FileSystem), new FolderCopier(FileSystem, new LimitedStreamCopier(FileSystem), NullLogger<FolderCopier>.Instance), FallbackLogger);

    /// <summary>
    /// What <see cref="Fallback" /> logged.
    /// </summary>
    protected FakeLogger<AppDataTrashFallback> FallbackLogger { get; } = new();

    /// <summary>
    /// What a <see cref="TrashWithFallback" /> made by the test logged.
    /// </summary>
    protected FakeLogger<TrashWithFallback> TrashLogger { get; } = new();

    /// <summary>
    /// Creates <c>mods/&lt;name&gt;</c> with a manifest and a nested file, and returns its path.
    /// </summary>
    protected string CreateModFolder(string name)
    {
        var folder = FileSystem.Path.Combine(ModsFolder, name);
        FileSystem.Directory.CreateDirectory(FileSystem.Path.Combine(folder, "data"));
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(folder, "modmanifest.json"), "{}");
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(folder, "data", "items.txt"), "items");
        return folder;
    }

    protected string FallbackPath(params string[] parts) =>
        FileSystem.Path.Combine([Paths.TrashFolder, .. parts]);
}