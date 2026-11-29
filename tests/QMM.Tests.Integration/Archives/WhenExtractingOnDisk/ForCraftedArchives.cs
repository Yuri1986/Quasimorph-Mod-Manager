using System.IO.Abstractions;

using QMM.Core.Archives.Exceptions;
using QMM.Core.Archives.Models;
using QMM.Tests.Common.Import.Services;

namespace QMM.Tests.Integration.Archives.WhenExtractingOnDisk;

/// <summary>
/// Spec "From archive": zip-slip, links and caps, with generated archives on a real temp folder.
/// </summary>
public class ForCraftedArchives : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("qmm-it-archive-");
    private readonly FileSystem _fileSystem = new();

    private string Destination => Path.Combine(_root.FullName, "staging", "abc");

    private ImportFixture Fixture(ArchiveLimits? limits = null) => new(_fileSystem, _root.FullName, limits);

    private IEnumerable<string> FilesOutsideTheDestination() =>
        Directory.EnumerateFiles(_root.FullName, "*", SearchOption.AllDirectories)
            .Where(path => !path.StartsWith(Destination + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                && !path.StartsWith(Path.Combine(_root.FullName, "downloads") + Path.DirectorySeparatorChar, StringComparison.Ordinal));

    private async Task<ArchiveExtractionException> Reject(string fileName, byte[] bytes, ArchiveLimits? limits = null)
    {
        var fixture = Fixture(limits);
        var path = fixture.WriteArchive(fileName, bytes);
        var exception = await Assert.ThrowsAsync<ArchiveExtractionException>(() => fixture.Extractor.ExtractAsync(path, Destination));
        return exception!;
    }

    [Test]
    public async Task ZipWithParentEntry_IsRejected_AndNothingIsWrittenOutside()
    {
        var bytes = new TestArchive().Mod("Mod", "Mod").File("../evil.txt", "evil").ToZip();

        var exception = await Reject("evil.zip", bytes);

        await Assert.That(exception.Message).IsEqualTo("The archive was rejected: its entry \"../evil.txt\" points outside the extraction folder.");
        await Assert.That(FilesOutsideTheDestination()).IsEmpty();
        // Every name is checked before the first file is written.
        await Assert.That(Directory.Exists(Path.Combine(Destination, "Mod"))).IsFalse();
    }

    [Test]
    public async Task TarGzWithParentEntry_IsRejected_AndNothingIsWrittenOutside()
    {
        await Reject("evil.tar.gz", new TestArchive().File("Mod/../../evil.txt", "evil").ToTarGz());

        await Assert.That(FilesOutsideTheDestination()).IsEmpty();
    }

    [Test]
    public async Task AbsoluteEntry_IsRejected()
    {
        var exception = await Reject("abs.tgz", new TestArchive().File("/tmp/evil.txt", "evil").ToTarGz());

        await Assert.That(exception.Message).Contains("is an absolute path");
    }

    [Test]
    public async Task ZipSymlinkEntry_IsRejected()
    {
        var exception = await Reject("link.zip", new TestArchive().Mod("Mod", "Mod").Link("Mod/home", "../../..").ToZip());

        await Assert.That(exception.Message).Contains("is a link");
    }

    [Test]
    public async Task TarSymlinkEntry_IsRejected()
    {
        var exception = await Reject("link.tar.gz", new TestArchive().Link("Mod/home", "/").File("Mod/home/evil.txt", "x").ToTarGz());

        await Assert.That(exception.Message).Contains("is a link");
        await Assert.That(FilesOutsideTheDestination()).IsEmpty();
    }

    [Test]
    public async Task TooManyEntries_FailsClearly()
    {
        var exception = await Reject("many.zip", new TestArchive().Mod("A", "A").Mod("B", "B").ToZip(), new ArchiveLimits(1024 * 1024, 3));

        await Assert.That(exception.Message).IsEqualTo("many.zip has more than 3 entries, so it was rejected.");
    }

    [Test]
    public async Task TooManyTarEntries_FailsClearly()
    {
        var exception = await Reject("many.tgz", new TestArchive().Mod("A", "A").Mod("B", "B").ToTarGz(), new ArchiveLimits(1024 * 1024, 3));

        await Assert.That(exception.Message).IsEqualTo("many.tgz has more than 3 entries, so it was rejected.");
    }

    [Test]
    public async Task TooLarge_FailsClearly()
    {
        var bytes = new TestArchive().File("Mod/big.bin", new string('x', 5000)).ToZip();

        var exception = await Reject("big.zip", bytes, new ArchiveLimits(4096, 100));

        await Assert.That(exception.Message).IsEqualTo("big.zip would extract to more than 4,096 bytes, so it was rejected.");
    }

    [Test]
    public async Task NestedTarGz_IsExtracted()
    {
        var fixture = Fixture();
        var path = fixture.WriteArchive("pack.tar.gz", new TestArchive().Folder("Pack/").Mod("Pack/ModA", "ModA").Mod("Pack/Sub/ModB", "ModB").ToTarGz());

        await fixture.Extractor.ExtractAsync(path, Destination);

        await Assert.That(File.Exists(Path.Combine(Destination, "Pack", "ModA", "modmanifest.json"))).IsTrue();
        await Assert.That(File.ReadAllText(Path.Combine(Destination, "Pack", "Sub", "ModB", "ModB.dll"))).IsEqualTo("dll");
    }

    public void Dispose()
    {
        _root.Delete(recursive: true);
        GC.SuppressFinalize(this);
    }
}