using System.IO.Abstractions;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.AppData.Models;
using QMM.Core.AppData.Services;
using QMM.Core.Installation.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModPrefs.Services;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Removal.Services;
using QMM.Core.Settings.Services;
using QMM.Core.Storage.Services;
using QMM.Core.Trash.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Time.Services;
using QMM.Tests.Common.Trash.Services;

namespace QMM.Tests.Common.Installation.Services;

/// <summary>
/// The real install pipeline (planner, installer, remover, leftover cleaner, state and <c>modprefs.json</c> stores) on any
/// <see cref="IFileSystem" />, with a game folder, a game data folder, an <c>&lt;AppData&gt;</c> folder and a staging
/// folder under the given root. The system trash deletes what it is given and records it. The installer and its
/// bookkeeping log to the loggers passed to the constructor, when they are given.
/// </summary>
public sealed class InstallPipeline : IDisposable
{
    public InstallPipeline(
        IFileSystem fileSystem,
        string root,
        ILogger<ModInstaller>? installerLogger = null,
        ILogger<InstallBookkeeper>? bookkeeperLogger = null)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        FileSystem = fileSystem;
        GameFolder = fileSystem.Path.Combine(root, "game");
        ModsFolder = fileSystem.Path.Combine(GameFolder, "mods");
        GameDataFolder = fileSystem.Path.Combine(root, "game-data");
        StagingFolder = fileSystem.Path.Combine(root, "staging");
        fileSystem.Directory.CreateDirectory(ModsFolder);
        fileSystem.Directory.CreateDirectory(GameDataFolder);
        fileSystem.Directory.CreateDirectory(StagingFolder);
        Settings.CurrentValue = new() { GameFolder = GameFolder, GameDataFolder = GameDataFolder };

        // The OS's own path comparison, so state lookups and folder matches agree with the fake file system.
        var location = Location = new FixedAppDataLocation(root)
        {
            PathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal,
        };
        var paths = new AppDataPaths(fileSystem, new AppDataOptions(fileSystem.Path.Combine(root, "app-data")), location, new PathContainment(new FileSystem(), location));
        UpdateStatuses = new ModUpdateStatusCache(location);
        SystemTrash = new FakeSystemTrash("test trash", fileSystem);
        var folderCopier = new FolderCopier(fileSystem, new LimitedStreamCopier(fileSystem), NullLogger<FolderCopier>.Instance);
        var trash = new TrashWithFallback([SystemTrash], new AppDataTrashFallback(fileSystem, Clock, paths, new FreePathFinder(fileSystem), folderCopier, NullLogger<AppDataTrashFallback>.Instance), fileSystem, NullLogger<TrashWithFallback>.Instance);
        var fileFinder = new CaseInsensitiveFileFinder(fileSystem);
        var manifestReader = new ModManifestReader(fileSystem, fileFinder, new ModManifestParser());
        StateStore = new ModStateStore(new JsonFileStore<ModStateDocument>(fileSystem, Clock, new AtomicFileWriter(fileSystem), new FreePathFinder(fileSystem), [], NullLogger<JsonFileStore<ModStateDocument>>.Instance), paths, location, NullLogger<ModStateStore>.Instance);
        ModPrefs = new ModPrefsStore(fileSystem, new AtomicFileWriter(fileSystem), new ModPrefsBackup(fileSystem, Clock, new FreePathFinder(fileSystem), NullLogger<ModPrefsBackup>.Instance), Settings, NullLogger<ModPrefsStore>.Instance);
        Scanner = new ModScanner(fileSystem, manifestReader, fileFinder, new ModSourceDetector(), StateStore, NullLogger<ModScanner>.Instance);
        var scanner = Scanner;
        var modsFolderResolver = new ModsFolderResolver(fileSystem);
        Swapper = new ModFolderSwapper(fileSystem, folderCopier, trash, NullLogger<ModFolderSwapper>.Instance);
        Planner = new InstallPlanner(
            Settings,
            modsFolderResolver,
            new ModRootLocator(fileSystem, manifestReader),
            scanner,
            StateStore,
            new TargetFolderSelector(new FolderNameSanitizer(), location),
            location);
        Installer = new ModInstaller(
            fileSystem,
            Clock,
            Planner,
            DuplicateResolver,
            Swapper,
            new InstallBookkeeper(fileSystem, StateStore, trash, ModPrefs, bookkeeperLogger ?? NullLogger<InstallBookkeeper>.Instance),
            new ModDependencyChecker(location),
            installerLogger ?? NullLogger<ModInstaller>.Instance);
        Remover = new ModRemover(Settings, modsFolderResolver, scanner, StateStore, trash, ModPrefs, UpdateStatuses, location, NullLogger<ModRemover>.Instance);
        Cleaner = new InstallLeftoverCleaner(fileSystem, trash, NullLogger<InstallLeftoverCleaner>.Instance);
    }

    public IFileSystem FileSystem { get; }

    public FakeClock Clock { get; } = new();

    public FakeSettingsMonitor Settings { get; } = new();

    /// <summary>
    /// The <c>&lt;AppData&gt;</c> location, with the OS's own path comparison for folder names.
    /// </summary>
    public FixedAppDataLocation Location { get; }

    /// <summary>
    /// The update statuses the remover forgets a removed mod in.
    /// </summary>
    public ModUpdateStatusCache UpdateStatuses { get; }

    public ScriptedDuplicateResolver DuplicateResolver { get; } = new();

    public FakeSystemTrash SystemTrash { get; }

    public string GameFolder { get; }

    public string ModsFolder { get; }

    public string GameDataFolder { get; }

    public string StagingFolder { get; }

    public string ModPrefsFile => FileSystem.Path.Combine(GameDataFolder, ModPrefsStore.FileName);

    public ModStateStore StateStore { get; }

    public ModScanner Scanner { get; }

    public ModPrefsStore ModPrefs { get; }

    public ModFolderSwapper Swapper { get; }

    public InstallPlanner Planner { get; }

    public ModInstaller Installer { get; }

    public ModRemover Remover { get; }

    public InstallLeftoverCleaner Cleaner { get; }

    /// <summary>
    /// Creates a mod folder at <paramref name="folder" /> (absolute) with a manifest and the given extra files
    /// (relative path → content), and returns it.
    /// </summary>
    public string WriteMod(string folder, string uniqueModName, IReadOnlyDictionary<string, string>? files = null, params string[] dependencies)
    {
        FileSystem.Directory.CreateDirectory(folder);
        var dependencyList = string.Join(", ", dependencies.Select(dependency => $"\"{dependency}\""));
        FileSystem.File.WriteAllText(
            FileSystem.Path.Combine(folder, "modmanifest.json"),
            $$"""{ "UniqueModName": "{{uniqueModName}}", "Dependencies": [{{dependencyList}}] }""");
        foreach (var (relative, content) in files ?? new Dictionary<string, string>())
        {
            var path = FileSystem.Path.Combine(folder, relative);
            FileSystem.Directory.CreateDirectory(FileSystem.Path.GetDirectoryName(path)!);
            FileSystem.File.WriteAllText(path, content);
        }

        return folder;
    }

    /// <summary>
    /// Stages a mod under the staging folder as <paramref name="name" /> and returns its source.
    /// </summary>
    public FakeModSource Stage(string name, string uniqueModName, string title = "", ulong? workshopId = null, IReadOnlyDictionary<string, string>? files = null, params string[] dependencies) =>
        new(FileSystem, WriteMod(FileSystem.Path.Combine(StagingFolder, name), uniqueModName, files, dependencies), title, workshopId);

    /// <summary>
    /// Creates a mod folder in the mods folder and returns its path.
    /// </summary>
    public string InstallManually(string folder, string uniqueModName, IReadOnlyDictionary<string, string>? files = null) =>
        WriteMod(FileSystem.Path.Combine(ModsFolder, folder), uniqueModName, files);

    /// <summary>
    /// Writes <c>modprefs.json</c> with the given content.
    /// </summary>
    public void WriteModPrefs(string json) => FileSystem.File.WriteAllText(ModPrefsFile, json);

    public void Dispose()
    {
        StateStore.Dispose();
        ModPrefs.Dispose();
    }
}