using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Services;

namespace QMM.Tests.Unit.Library.WhenScanningModsFolder;

/// <summary>
/// A mod folder that can't be listed, or that is deleted during the scan, never fails the whole scan.
/// </summary>
public class ForUnreadableModFolder : LibraryTestBase
{
    private readonly ICaseInsensitiveFileFinder _finder = Substitute.For<ICaseInsensitiveFileFinder>();

    public ForUnreadableModFolder()
    {
        var real = new CaseInsensitiveFileFinder(FileSystem);
        _finder.Find(Arg.Any<string>(), Arg.Any<string>()).Returns(call => real.Find(call.ArgAt<string>(0), call.ArgAt<string>(1)));
    }

    private ModScanner Scanner(ILogger<ModScanner>? logger = null) =>
        new(
            FileSystem,
            new ModManifestReader(FileSystem, _finder, new ModManifestParser()),
            _finder,
            new ModSourceDetector(),
            CreateStateStore(),
            logger ?? NullLogger<ModScanner>.Instance);

    [Test]
    [Arguments("modmanifest.json")]
    [Arguments("thumbnail.png")]
    public async Task TheModIsListedWithAnInvalidManifestAndNoThumbnail_AndTheOthersAreScanned(string failingLookup)
    {
        var locked = CreateMod("Locked", "LockedMod");
        CreateMod("Readable", "ReadableMod");
        _finder.Find(locked, failingLookup).Returns(_ => throw new UnauthorizedAccessException("Access denied"));
        var logger = new FakeLogger<ModScanner>();

        var mods = await Scanner(logger).ScanAsync(ModsFolder);

        var mod = mods.Single(m => m.Folder == "Locked");
        await Assert.That(mod.Manifest.Status).IsEqualTo(ManifestStatus.Invalid);
        await Assert.That(mod.Manifest.Error).IsEqualTo("modmanifest.json couldn't be read: Access denied");
        await Assert.That(mod.ThumbnailPath).IsNull();
        await Assert.That(mods.Single(m => m.Folder == "Readable").UniqueModName).IsEqualTo("ReadableMod");
        await Assert.That(logger.Collector.GetSnapshot().Any(entry => entry.Level == LogLevel.Warning)).IsTrue();
    }

    [Test]
    public async Task AFolderDeletedDuringTheScan_IsSkipped()
    {
        var vanishing = CreateMod("Vanishing", "VanishingMod");
        CreateMod("Readable", "ReadableMod");
        _finder.Find(vanishing, Arg.Any<string>()).Returns(_ =>
        {
            FileSystem.Directory.Delete(vanishing, recursive: true);
            throw new DirectoryNotFoundException("Gone");
        });

        var mods = await Scanner().ScanAsync(ModsFolder);

        await Assert.That(mods.Select(m => m.Folder)).IsEquivalentTo(["Readable"]);
    }
}