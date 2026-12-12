using QMM.Core.GitHub.Models;
using QMM.Core.Import.Models;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Time.Services;
using QMM.Tests.Unit.Installation;

namespace QMM.Tests.Unit.Import.WhenInstallingImportedMod;

/// <summary>
/// Spec "From archive": the folder name, the <c>-2</c> suffix and the duplicate prompt's source warning.
/// </summary>
public class ForFolderNames : InstallTestBase
{
    private static readonly ArchiveModSource Archive = new("ShowHunger.zip", new string('a', 64), FakeClock.DefaultStart);

    private ImportedModSource Stage(string uniqueModName) =>
        new(Pipeline.WriteMod(FileSystem.Path.Combine(Pipeline.StagingFolder, "import", uniqueModName), uniqueModName), Archive);

    [Test]
    public async Task NewMod_InstallsAsTheSanitizedUniqueModName_WithTheArchiveSource()
    {
        var result = await Pipeline.Installer.InstallAsync(Stage("NBKRedSpy_ShowHunger"));

        await Assert.That(result.Folder).IsEqualTo("NBKRedSpy_ShowHunger");
        await Assert.That(LoggedTargetReason()).IsEqualTo(nameof(TargetFolderReason.New));
        await Assert.That((await Pipeline.StateStore.LoadAsync())[result.Folder].Source).IsEqualTo(Archive);
        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
    }

    [Test]
    public async Task NameTakenByAnotherMod_GetsDashTwo()
    {
        Pipeline.InstallManually("NBKRedSpy_ShowHunger", "SomeoneElse_Mod");
        Pipeline.InstallManually("NBKRedSpy_ShowHunger-2", "AThirdMod");

        var result = await Pipeline.Installer.InstallAsync(Stage("NBKRedSpy_ShowHunger"));

        await Assert.That(result.Folder).IsEqualTo("NBKRedSpy_ShowHunger-3");
        await Assert.That(LoggedTargetReason()).IsEqualTo(nameof(TargetFolderReason.New));
    }

    [Test]
    public async Task SameModInThatFolder_IsReinstalledInPlace()
    {
        Pipeline.InstallManually("NBKRedSpy_ShowHunger", "NBKRedSpy_ShowHunger");

        var result = await Pipeline.Installer.InstallAsync(Stage("NBKRedSpy_ShowHunger"));

        await Assert.That(result.Folder).IsEqualTo("NBKRedSpy_ShowHunger");
        await Assert.That(LoggedTargetReason()).IsEqualTo(nameof(TargetFolderReason.ReinstalledInPlace));
        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
    }

    [Test]
    public async Task SameModInThatFolder_TrackedAsGitHub_AsksWithTheLosesUpdatesWarning_InsteadOfReinstallingInPlace()
    {
        Pipeline.InstallManually("NBKRedSpy_ShowHunger", "NBKRedSpy_ShowHunger");
        var gitHub = new GitHubModSource("NBKRedSpy", "QM_ShowHunger", "*.zip", "v1.0", FakeClock.DefaultStart, false, false);
        await Pipeline.StateStore.SetAsync(new ModStateEntry(
            "NBKRedSpy_ShowHunger", "Show Hunger", "NBKRedSpy_ShowHunger", gitHub, null, FakeClock.DefaultStart));

        var result = await Pipeline.Installer.InstallAsync(Stage("NBKRedSpy_ShowHunger"));

        var conflict = Pipeline.DuplicateResolver.Conflicts.Single();
        await Assert.That(conflict.TargetFolder).IsEqualTo("NBKRedSpy_ShowHunger-2");
        await Assert.That(conflict.FoldersLosingUpdates).IsEquivalentTo(["NBKRedSpy_ShowHunger"]);
        await Assert.That(conflict.Source).IsEqualTo(Archive);
        await Assert.That(result.Folder).IsEqualTo("NBKRedSpy_ShowHunger-2");
        await Assert.That((await Pipeline.StateStore.LoadAsync())["NBKRedSpy_ShowHunger"].Source).IsEqualTo(gitHub);
    }

    [Test]
    public async Task AModPackModInstalledAgainFromGitHub_OverItsGitHubTrackedFolder_IsReinstalledInPlace()
    {
        Pipeline.InstallManually("NBKRedSpy_ShowHunger", "NBKRedSpy_ShowHunger");
        var gitHub = new GitHubModSource("NBKRedSpy", "QM_Pack", "*.zip", "v1.0", FakeClock.DefaultStart, false, false);
        await Pipeline.StateStore.SetAsync(new ModStateEntry(
            "NBKRedSpy_ShowHunger", "Show Hunger", "NBKRedSpy_ShowHunger", gitHub, null, FakeClock.DefaultStart));
        var staged = Pipeline.WriteMod(
            FileSystem.Path.Combine(Pipeline.StagingFolder, "pack", "NBKRedSpy_ShowHunger"), "NBKRedSpy_ShowHunger");
        var packMod = new GitHubReleaseModSource(
            staged, gitHub with { Tag = "v1.1" }, GitHubReleaseShape.ModPack, Pipeline.Location.PathComparison);

        var result = await Pipeline.Installer.InstallAsync(packMod);

        await Assert.That(result.Folder).IsEqualTo("NBKRedSpy_ShowHunger");
        await Assert.That(LoggedTargetReason()).IsEqualTo(nameof(TargetFolderReason.ReinstalledInPlace));
        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
    }

    [Test]
    public async Task SameModInThatFolder_TrackedAsAnArchive_IsStillReinstalledInPlace()
    {
        Pipeline.InstallManually("NBKRedSpy_ShowHunger", "NBKRedSpy_ShowHunger");
        await Pipeline.StateStore.SetAsync(new ModStateEntry(
            "NBKRedSpy_ShowHunger", "Show Hunger", "NBKRedSpy_ShowHunger", Archive, null, FakeClock.DefaultStart));

        var result = await Pipeline.Installer.InstallAsync(Stage("NBKRedSpy_ShowHunger"));

        await Assert.That(result.Folder).IsEqualTo("NBKRedSpy_ShowHunger");
        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
    }

    [Test]
    public async Task ReplacingAWorkshopMod_WarnsThatItLosesUpdates()
    {
        Pipeline.InstallManually("3100000000 Show Hunger", "NBKRedSpy_ShowHunger");
        Pipeline.InstallManually("Manual Hunger", "NBKRedSpy_ShowHunger");

        await Pipeline.Installer.InstallAsync(Stage("NBKRedSpy_ShowHunger"));

        var conflict = Pipeline.DuplicateResolver.Conflicts.Single();
        await Assert.That(conflict.OtherFolders).IsEquivalentTo(["3100000000 Show Hunger", "Manual Hunger"]);
        await Assert.That(conflict.FoldersLosingUpdates).IsEquivalentTo(["3100000000 Show Hunger"]);
    }

    [Test]
    public async Task WorkshopInstall_NeverWarnsAboutLosingUpdates()
    {
        Pipeline.InstallManually("3100000000 Show Hunger", "NBKRedSpy_ShowHunger");

        await Pipeline.Installer.InstallAsync(Pipeline.Stage("3300000000", "NBKRedSpy_ShowHunger", "Show Hunger", 3300000000));

        await Assert.That(Pipeline.DuplicateResolver.Conflicts.Single().FoldersLosingUpdates).IsEmpty();
    }

    [Test]
    public async Task ReplaceAnswer_SwitchesTheSourceToArchive()
    {
        Pipeline.InstallManually("3100000000 Show Hunger", "NBKRedSpy_ShowHunger");
        Pipeline.DuplicateResolver.Answer = DuplicateResolution.Replace;

        var result = await Pipeline.Installer.InstallAsync(Stage("NBKRedSpy_ShowHunger"));

        await Assert.That(result.ReplacedFolders).IsEquivalentTo(["3100000000 Show Hunger"]);
        await Assert.That((await Pipeline.StateStore.LoadAsync()).Values.Single().Source).IsTypeOf<ArchiveModSource>();
    }
}