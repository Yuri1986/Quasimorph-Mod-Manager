using System.IO.Abstractions;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.AppData.Models;
using QMM.Core.AppData.Services;
using QMM.Core.Archives.Models;
using QMM.Core.Archives.Services;
using QMM.Core.GitHub.Services;
using QMM.Core.Import.Services;
using QMM.Core.Library.Services;
using QMM.Core.ModBackups.Services;
using QMM.Core.Storage.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Common.Import.Services;

/// <summary>
/// The real archive extractor and import services on any <see cref="IFileSystem" />, with <c>&lt;AppData&gt;</c> at
/// <c>&lt;root&gt;/app-data</c> (the same folder <c>InstallPipeline</c> uses for the same root).
/// </summary>
public sealed class ImportFixture
{
    public ImportFixture(IFileSystem fileSystem, string root, ArchiveLimits? limits = null, StringComparison? pathComparison = null)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        FileSystem = fileSystem;
        Root = root;
        Limits = limits ?? ArchiveLimits.Default;
        // The OS's own path comparison unless the test picks one.
        var location = new FixedAppDataLocation(root)
        {
            PathComparison = pathComparison ?? (OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal),
        };
        var paths = new AppDataPaths(fileSystem, new AppDataOptions(fileSystem.Path.Combine(root, "app-data")), location, new PathContainment(new FileSystem(), location));
        var containment = new PathContainment(fileSystem, location);
        StagingFolder = paths.StagingFolder;
        Staging = new StagingArea(fileSystem, paths, containment, NullLogger<StagingArea>.Instance);
        Extractor = new ArchiveExtractor(fileSystem, new ArchiveEntryPathResolver(fileSystem, containment), new LimitedStreamCopier(fileSystem), Limits);
        RootFinder = new ModRootFinder(fileSystem, new ModManifestReader(fileSystem, new CaseInsensitiveFileFinder(fileSystem), new ModManifestParser()));
        BackupReader = new ModBackupReader(
            fileSystem,
            [
                new WorkshopSourceRestorer(new WorkshopModSourceFactory(fileSystem, containment, new FolderNameSanitizer(), new FakeSettingsMonitor())),
                new GitHubSourceRestorer(new GitHubUrls(), new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()), location, NullLogger<GitHubSourceRestorer>.Instance),
            ],
            location,
            NullLogger<ModBackupReader>.Instance);
        Preparer = new ImportPreparer(fileSystem, Extractor, Staging, RootFinder, Clock, new FolderCopier(fileSystem, new LimitedStreamCopier(fileSystem), NullLogger<FolderCopier>.Instance), containment, Limits, BackupReader, NullLogger<ImportPreparer>.Instance);
    }

    public IFileSystem FileSystem { get; }

    public string Root { get; }

    public ArchiveLimits Limits { get; }

    public FakeClock Clock { get; } = new();

    /// <summary>
    /// <c>&lt;AppData&gt;/staging</c>.
    /// </summary>
    public string StagingFolder { get; }

    public StagingArea Staging { get; }

    public ArchiveExtractor Extractor { get; }

    public ModRootFinder RootFinder { get; }

    public ModBackupReader BackupReader { get; }

    public ImportPreparer Preparer { get; }

    /// <summary>
    /// Writes <paramref name="bytes" /> to <c>&lt;root&gt;/downloads/&lt;fileName&gt;</c> and returns its path.
    /// </summary>
    public string WriteArchive(string fileName, byte[] bytes)
    {
        var folder = FileSystem.Path.Combine(Root, "downloads");
        FileSystem.Directory.CreateDirectory(folder);
        var path = FileSystem.Path.Combine(folder, fileName);
        FileSystem.File.WriteAllBytes(path, bytes);
        return path;
    }

    /// <summary>
    /// The folders and files left under the staging folder (empty when it is gone).
    /// </summary>
    public IReadOnlyList<string> StagingLeftovers() =>
        FileSystem.Directory.Exists(StagingFolder)
            ? [.. FileSystem.Directory.EnumerateFileSystemEntries(StagingFolder)]
            : [];
}