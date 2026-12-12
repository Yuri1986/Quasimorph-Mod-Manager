using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.GitHub.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModBackups.Models;
using QMM.Core.ModBackups.Services;
using QMM.Core.Storage.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.ModBackups.WhenRestoringSource;

/// <summary>
/// Each restorer handles only its own kind (what each restores is covered through the reader in
/// <c>WhenReadingBackup.ForMetadata</c>).
/// </summary>
public class ForKinds : BackupTestBase
{
    private static ModBackupEntry Entry(ModSource source) => new("Mod", "Mod", "Mod", source, null, DateTimeOffset.UnixEpoch);

    public static IEnumerable<Func<ModSource>> OtherKinds()
    {
        yield return () => new ArchiveModSource("mod.zip", null, DateTimeOffset.UnixEpoch);
        yield return () => new ManualModSource();
    }

    [Test]
    [MethodDataSource(nameof(OtherKinds))]
    public async Task TheWorkshopRestorer_HandlesOnlyWorkshopSources(ModSource other)
    {
        var restorer = new WorkshopSourceRestorer(new WorkshopModSourceFactory(FileSystem, new PathContainment(FileSystem, Location), new FolderNameSanitizer(), new FakeSettingsMonitor()));

        await Assert.That(restorer.Handles(Entry(new WorkshopModSource(1)))).IsTrue();
        await Assert.That(restorer.Handles(Entry(new GitHubModSource("owner", "repo", "*.zip", "v1", null, false)))).IsFalse();
        await Assert.That(restorer.Handles(Entry(other))).IsFalse();
    }

    [Test]
    [MethodDataSource(nameof(OtherKinds))]
    public async Task TheGitHubRestorer_HandlesOnlyGitHubSources(ModSource other)
    {
        var restorer = new GitHubSourceRestorer(new GitHubUrls(), new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()), Location, NullLogger<GitHubSourceRestorer>.Instance);

        await Assert.That(restorer.Handles(Entry(new GitHubModSource("owner", "repo", "*.zip", "v1", null, false)))).IsTrue();
        await Assert.That(restorer.Handles(Entry(new WorkshopModSource(1)))).IsFalse();
        await Assert.That(restorer.Handles(Entry(other))).IsFalse();
    }
}