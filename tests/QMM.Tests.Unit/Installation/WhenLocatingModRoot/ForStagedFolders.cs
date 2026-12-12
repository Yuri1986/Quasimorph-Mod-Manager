using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Services;
using QMM.Core.Library.Services;
using QMM.Core.Storage.Services;

namespace QMM.Tests.Unit.Installation.WhenLocatingModRoot;

/// <summary>
/// Install path step 2.
/// </summary>
public class ForStagedFolders : InstallTestBase
{
    private ModRootLocator Locator =>
        new(FileSystem, new ModManifestReader(FileSystem, new CaseInsensitiveFileFinder(FileSystem), new ModManifestParser()));

    [Test]
    public async Task ManifestAtTheTop_IsTheRoot()
    {
        var folder = Pipeline.WriteMod(Staged("top"), "TopMod");

        var root = await Locator.LocateAsync(folder);

        await Assert.That(root.Path).IsEqualTo(folder);
        await Assert.That(root.Manifest.UniqueModName).IsEqualTo("TopMod");
    }

    [Test]
    public async Task OneWrappedSubfolder_IsTheRoot()
    {
        var wrapper = Staged("wrapper");
        var inner = Pipeline.WriteMod(FileSystem.Path.Combine(wrapper, "WrappedMod"), "WrappedMod");

        var root = await Locator.LocateAsync(wrapper);

        await Assert.That(root.Path).IsEqualTo(inner);
    }

    [Test]
    public async Task UnreadableManifest_FailsWithItsPath()
    {
        var folder = Pipeline.WriteMod(Staged("locked"), "LockedMod");
        var manifest = FileSystem.Path.Combine(folder, "modmanifest.json");
        FileSystem.GetFile(manifest).AllowedFileShare = FileShare.None;

        await Assert.That(() => Locator.LocateAsync(folder))
            .Throws<ModInstallException>()
            .WithMessageContaining($"{manifest} couldn't be read: ");
    }

    [Test]
    public async Task ManifestWithoutUniqueModName_Fails()
    {
        var folder = Staged("invalid");
        FileSystem.Directory.CreateDirectory(folder);
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(folder, "modmanifest.json"), """{ "Assemblies": [] }""");

        var exception = await Assert.ThrowsAsync<ModInstallException>(() => Locator.LocateAsync(folder));

        await Assert.That(exception!.Message).Contains("UniqueModName");
    }

    private string Staged(string name) => FileSystem.Path.Combine(Pipeline.StagingFolder, name);
}