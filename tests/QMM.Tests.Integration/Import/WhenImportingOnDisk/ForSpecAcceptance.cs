using System.IO.Compression;

using QMM.Core.Import.Exceptions;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Import.Services;
using QMM.Tests.Integration.Installation;

namespace QMM.Tests.Integration.Import.WhenImportingOnDisk;

/// <summary>
/// Spec acceptance tests 21–24 on a real file system, through the preparer and the installer (the UI's picker and
/// dialogs are covered by unit tests).
/// </summary>
public class ForSpecAcceptance : OnDiskInstallTestBase
{
    private ImportFixture Import => field ??= new ImportFixture(FileSystem, Path.GetDirectoryName(Pipeline.GameFolder)!);

    private async Task InstallAllAsync(Core.Import.Models.ImportPackage package)
    {
        try
        {
            foreach (var root in package.Roots)
            {
                await Pipeline.Installer.InstallAsync(new Core.Import.Models.ImportedModSource(root.Path, package.Source));
            }
        }
        finally
        {
            await Import.Staging.DeleteFolderAsync(package.StagingFolder);
        }
    }

    [Test]
    public async Task Test21_ZippedModFolder_InstallsUnderItsUniqueModName_WithoutTheDuplicateCheck()
    {
        var original = Pipeline.InstallManually("ShowHunger", "NBKRedSpy_ShowHunger", new Dictionary<string, string> { ["ShowHunger.dll"] = "dll" });
        var zip = Path.Combine(Path.GetDirectoryName(Pipeline.GameFolder)!, "ShowHunger.zip");
        ZipFile.CreateFromDirectory(original, zip, CompressionLevel.Fastest, includeBaseDirectory: true);
        Directory.Delete(original, recursive: true);

        await InstallAllAsync(await Import.Preparer.PrepareArchiveAsync(zip));

        await Assert.That(ModsFolderEntries()).IsEquivalentTo(["NBKRedSpy_ShowHunger"]);
        await Assert.That(File.ReadAllText(ModFile("NBKRedSpy_ShowHunger", "ShowHunger.dll"))).IsEqualTo("dll");
        var source = (await Pipeline.StateStore.LoadAsync())["NBKRedSpy_ShowHunger"].Source;
        await Assert.That(source).IsTypeOf<ArchiveModSource>();
        await Assert.That(((ArchiveModSource)source).FileName).IsEqualTo("ShowHunger.zip");
        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task Test22_ZipWithTwoMods_FindsBoth_AndBothInstall()
    {
        var path = Import.WriteArchive("Pack.zip", new TestArchive().Mod("Pack/ModA", "ModA").Mod("Pack/ModB", "ModB").ToZip());

        var package = await Import.Preparer.PrepareArchiveAsync(path);
        await Assert.That(package.Roots.Select(root => root.RelativePath)).IsEquivalentTo(["Pack/ModA", "Pack/ModB"]);
        await InstallAllAsync(package);

        await Assert.That(ModsFolderEntries()).IsEquivalentTo(["ModA", "ModB"]);
    }

    [Test]
    public async Task Test23_CraftedZipWithParentEntry_IsRejected_AndNothingIsWrittenOutsideStaging()
    {
        var parent = Path.GetDirectoryName(Import.StagingFolder)!;
        var path = Import.WriteArchive("evil.zip", new TestArchive().Mod("Mod", "Mod").File("../evil.txt", "evil").ToZip());

        await Assert.ThrowsAsync<ModImportException>(() => Import.Preparer.PrepareArchiveAsync(path));

        await Assert.That(File.Exists(Path.Combine(parent, "evil.txt"))).IsFalse();
        await Assert.That(Directory.EnumerateFiles(Import.Root, "evil.txt", SearchOption.AllDirectories)).IsEmpty();
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
    }

    [Test]
    public async Task Test24_ZipWithoutManifest_FailsWithTheClearMessage_AndStagingIsCleanedUp()
    {
        var path = Import.WriteArchive("NotAMod.zip", new TestArchive().File("Docs/readme.txt", "hi").ToZip());

        var exception = await Assert.ThrowsAsync<ModImportException>(() => Import.Preparer.PrepareArchiveAsync(path));

        await Assert.That(exception!.Message).IsEqualTo("No modmanifest.json found in NotAMod.zip.");
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
        await Assert.That(ModsFolderEntries()).IsEmpty();
    }

    [Test]
    public async Task AddFolder_CopiesTheFolder_AndLeavesTheOriginal()
    {
        var original = Pipeline.WriteMod(Path.Combine(Import.Root, "unpacked", "ShowHunger"), "NBKRedSpy_ShowHunger");

        await InstallAllAsync(await Import.Preparer.PrepareFolderAsync(original));

        await Assert.That(ModsFolderEntries()).IsEquivalentTo(["NBKRedSpy_ShowHunger"]);
        await Assert.That(File.Exists(Path.Combine(original, "modmanifest.json"))).IsTrue();
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
    }
}