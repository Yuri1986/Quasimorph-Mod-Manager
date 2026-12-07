using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Library.WhenScanningModsFolder;

/// <summary>
/// Spec acceptance test 1, listing part: an existing install with <c>"&lt;id&gt; &lt;Title&gt;"</c> and plain folders.
/// </summary>
public class ForExistingInstall : LibraryTestBase
{
    [Test]
    public async Task IdFolders_AreWorkshop_AndPlainNames_AreManual()
    {
        CreateMod("3781456854 Upgradeable Backpacks", "UpgradeableBackpacks");
        CreateMod("3348894966", "DoubleBackpack");
        CreateMod("MCM", "Crynano_ModConfigMenu");
        CreateMod("QM_CentralManagement", "QM_CentralManagement");

        var mods = await CreateScanner().ScanAsync(ModsFolder);

        await Assert.That(mods.Select(mod => mod.Folder))
            .IsEquivalentTo(["3348894966", "3781456854 Upgradeable Backpacks", "MCM", "QM_CentralManagement"]);
        await Assert.That(mods[0].Source).IsEqualTo(new WorkshopModSource(3348894966));
        await Assert.That(mods[1].Source).IsEqualTo(new WorkshopModSource(3781456854));
        await Assert.That(mods[2].Source).IsTypeOf<ManualModSource>();
        await Assert.That(mods[3].Source).IsTypeOf<ManualModSource>();
        await Assert.That(mods[2].UniqueModName).IsEqualTo("Crynano_ModConfigMenu");
        await Assert.That(mods[2].FolderPath).IsEqualTo(FileSystem.Path.Combine(ModsFolder, "MCM"));
    }

    [Test]
    public async Task StateIsUsedFirst()
    {
        CreateMod("3348894966 Double Backpack Size", "DoubleBackpack");
        var github = new GitHubModSource("owner", "repo", "*.zip", "v1", null, false);
        using var stateStore = CreateStateStore();
        await stateStore.SetAsync(Entry("3348894966 Double Backpack Size", github, "DoubleBackpack"));

        var mod = (await CreateScanner(stateStore).ScanAsync(ModsFolder)).Single();

        await Assert.That(mod.Source).IsEqualTo(github);
        await Assert.That(mod.State).IsNotNull();
    }

    [Test]
    public async Task ManifestProblems_AreReported_NotThrown()
    {
        CreateMod("NoManifest", null);
        CreateModWithManifestText("Broken", "{ \"UniqueModName\": ");

        var mods = await CreateScanner().ScanAsync(ModsFolder);

        await Assert.That(mods.Single(mod => mod.Folder == "NoManifest").Manifest.Status).IsEqualTo(ManifestStatus.Missing);
        await Assert.That(mods.Single(mod => mod.Folder == "Broken").Manifest.Status).IsEqualTo(ManifestStatus.Invalid);
        await Assert.That(mods.All(mod => mod.UniqueModName is null)).IsTrue();
    }

    [Test]
    public async Task ManifestAndThumbnailNames_MatchCaseInsensitively()
    {
        var folder = CreateModWithManifestText("WindowsMade", null);
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(folder, "ModManifest.JSON"), """{ "UniqueModName": "A" }""");
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(folder, "Thumbnail.PNG"), string.Empty);

        var mod = (await CreateScanner().ScanAsync(ModsFolder)).Single();

        await Assert.That(mod.UniqueModName).IsEqualTo("A");
        await Assert.That(mod.ThumbnailPath).IsNotNull();
    }

    [Test]
    public async Task LeftoversAndFiles_AreSkipped()
    {
        CreateMod("MCM", "Crynano_ModConfigMenu");
        CreateMod("MCM.qmm-tmp", "Crynano_ModConfigMenu");
        CreateMod("MCM.qmm-old", "Crynano_ModConfigMenu");
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(ModsFolder, "readme.txt"), string.Empty);

        var mods = await CreateScanner().ScanAsync(ModsFolder);

        await Assert.That(mods.Select(mod => mod.Folder)).IsEquivalentTo(["MCM"]);
        await Assert.That(mods[0].ThumbnailPath).IsNull();
    }

    [Test]
    public async Task AMissingModsFolder_GivesAnEmptyList()
    {
        await Assert.That(await CreateScanner().ScanAsync(ModsFolder)).IsEmpty();
    }
}