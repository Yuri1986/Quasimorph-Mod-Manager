using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.Core.Library.Models;
using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Library.WhenScanningModsFolder;

public class ForUnreadableManifest : LibraryTestBase
{
    [Test]
    public async Task TheModIsListed_WithTheScannersOwnMessage_AndAWarning()
    {
        var folder = CreateMod("Locked", "LockedMod");
        FileSystem.GetFile(FileSystem.Path.Combine(folder, "modmanifest.json")).AllowedFileShare = FileShare.None;
        var logger = new FakeLogger<ModScanner>();

        var mod = (await CreateScanner(logger: logger).ScanAsync(ModsFolder)).Single();

        await Assert.That(mod.Manifest.Status).IsEqualTo(ManifestStatus.Invalid);
        await Assert.That(mod.Manifest.Error).StartsWith("modmanifest.json couldn't be read: ");
        await Assert.That(logger.Collector.GetSnapshot().Any(entry => entry.Level == LogLevel.Warning)).IsTrue();
    }
}