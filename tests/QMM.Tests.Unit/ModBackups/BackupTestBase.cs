using System.IO.Compression;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Archives.Services;
using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.ModBackups;

/// <summary>
/// The backup writer on an in-memory file system, with a mods folder under the temp folder (so its paths are rooted on
/// every OS) and helpers to write a mod and read a zip back.
/// </summary>
public abstract class BackupTestBase
{
    protected BackupTestBase()
    {
        Root = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-backup-tests");
        ModsFolder = FileSystem.Path.Combine(Root, "mods");
        BackupFolder = FileSystem.Path.Combine(Root, "backups");
        FileSystem.Directory.CreateDirectory(ModsFolder);
        FileSystem.Directory.CreateDirectory(BackupFolder);
        Location = new FixedAppDataLocation(Root)
        {
            PathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal,
        };
        Clock.Set(new DateTimeOffset(2026, 12, 8, 21, 30, 0, TimeSpan.Zero));
    }

    protected FakeFileSystem FileSystem { get; } = new();

    protected FakeClock Clock { get; } = new();

    protected FixedAppDataLocation Location { get; }

    protected string Root { get; }

    protected string ModsFolder { get; }

    protected string BackupFolder { get; }

    protected ModBackupWriter CreateWriter() =>
        new(
            FileSystem,
            new AtomicFileWriter(FileSystem),
            new PathContainment(FileSystem, Location),
            Clock,
            new ArchiveEntryPathResolver(FileSystem, new PathContainment(FileSystem, Location)),
            NullLogger<ModBackupWriter>.Instance);

    /// <summary>
    /// Writes a mod folder with a manifest and <paramref name="files" /> (relative paths with <c>/</c>) and returns
    /// it as the scanner would list it.
    /// </summary>
    protected InstalledMod WriteMod(
        string folder,
        string uniqueModName,
        ModSource source,
        ModStateEntry? state = null,
        params string[] files)
    {
        var path = FileSystem.Path.Combine(ModsFolder, folder);
        FileSystem.Directory.CreateDirectory(path);
        FileSystem.File.WriteAllText(
            FileSystem.Path.Combine(path, "modmanifest.json"),
            $$"""{ "UniqueModName": "{{uniqueModName}}", "Assemblies": [], "Dependencies": [] }""");
        foreach (var file in files)
        {
            var filePath = FileSystem.Path.Combine([path, .. file.Split('/')]);
            FileSystem.Directory.CreateDirectory(FileSystem.Path.GetDirectoryName(filePath)!);
            FileSystem.File.WriteAllText(filePath, file);
        }

        return new InstalledMod(
            folder,
            path,
            new ManifestReadResult(ManifestStatus.Valid, new ModManifest(uniqueModName, [], []), null),
            source,
            state,
            null);
    }

    /// <summary>
    /// The entry names of the zip at <paramref name="path" />, in the order they were written.
    /// </summary>
    protected IReadOnlyList<string> ZipEntries(string path)
    {
        using var stream = FileSystem.File.OpenRead(path);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        return [.. zip.Entries.Select(entry => entry.FullName)];
    }

    /// <summary>
    /// The text of the entry <paramref name="name" /> of the zip at <paramref name="path" />.
    /// </summary>
    protected string ZipText(string path, string name)
    {
        using var stream = FileSystem.File.OpenRead(path);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        using var reader = new StreamReader(zip.GetEntry(name)!.Open());
        return reader.ReadToEnd();
    }
}