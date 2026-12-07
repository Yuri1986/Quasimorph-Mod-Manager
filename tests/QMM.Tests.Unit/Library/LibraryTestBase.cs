using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library;

/// <summary>
/// An in-memory file system with a mods folder and an <c>&lt;AppData&gt;</c> folder, and the real library services
/// on top of it.
/// </summary>
public abstract class LibraryTestBase
{
    protected LibraryTestBase()
    {
        var root = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-library");
        ModsFolder = FileSystem.Path.Combine(root, "game", "mods");
        StateFile = FileSystem.Path.Combine(root, "app-data", "state.json");
        Paths.StateFile.Returns(StateFile);
    }

    protected FakeFileSystem FileSystem { get; } = new();

    protected FakeClock Clock { get; } = new();

    protected IAppDataPaths Paths { get; } = Substitute.For<IAppDataPaths>();

    /// <summary>
    /// How state.json's folder keys are compared: like the real OS by default, so it agrees with the fake file system.
    /// </summary>
    protected FixedAppDataLocation Location { get; set; } = new(Path.GetTempPath())
    {
        PathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal,
    };

    protected string ModsFolder { get; }

    protected string StateFile { get; }

    protected ModStateStore CreateStateStore(ILogger<ModStateStore>? logger = null) =>
        new(new JsonFileStore<ModStateDocument>(FileSystem, Clock, new AtomicFileWriter(FileSystem), new FreePathFinder(FileSystem), [], NullLogger<JsonFileStore<ModStateDocument>>.Instance), Paths, Location, logger ?? NullLogger<ModStateStore>.Instance);

    protected ModScanner CreateScanner(ModStateStore? stateStore = null, ILogger<ModScanner>? logger = null) =>
        new(
            FileSystem,
            new ModManifestReader(FileSystem, new CaseInsensitiveFileFinder(FileSystem), new ModManifestParser()),
            new CaseInsensitiveFileFinder(FileSystem),
            new ModSourceDetector(),
            stateStore ?? CreateStateStore(),
            logger ?? NullLogger<ModScanner>.Instance);

    /// <summary>
    /// Creates the mod folder <paramref name="folder" />, with a manifest for <paramref name="uniqueModName" /> and
    /// <paramref name="dependencies" /> unless the name is <see langword="null" />.
    /// </summary>
    protected string CreateMod(string folder, string? uniqueModName, params string[] dependencies)
    {
        var dependencyList = string.Join(", ", dependencies.Select(dependency => $"\"{dependency}\""));
        return CreateModWithManifestText(
            folder,
            uniqueModName is null
                ? null
                : $$"""{ "UniqueModName": "{{uniqueModName}}", "Assemblies": ["{{uniqueModName}}.dll"], "Dependencies": [{{dependencyList}}] }""");
    }

    /// <summary>
    /// Creates the mod folder <paramref name="folder" /> with <paramref name="manifest" /> as its
    /// <c>modmanifest.json</c>, or without one when <see langword="null" />.
    /// </summary>
    protected string CreateModWithManifestText(string folder, string? manifest)
    {
        var path = FileSystem.Path.Combine(ModsFolder, folder);
        FileSystem.Directory.CreateDirectory(path);
        if (manifest is not null)
        {
            FileSystem.File.WriteAllText(FileSystem.Path.Combine(path, "modmanifest.json"), manifest);
        }

        return path;
    }

    protected void WriteStateFile(string json)
    {
        FileSystem.Directory.CreateDirectory(FileSystem.Path.GetDirectoryName(StateFile)!);
        FileSystem.File.WriteAllText(StateFile, json);
    }

    protected static ModStateEntry Entry(string folder, ModSource source, string uniqueModName = "SomeMod") =>
        new(folder, folder, uniqueModName, source, null, FakeClock.DefaultStart);
}