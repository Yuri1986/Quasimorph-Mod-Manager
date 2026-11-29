using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Installation.WhenChoosingTargetFolder;

/// <summary>
/// Install path step 3: tracked, then adopted, then new.
/// </summary>
public class ForExistingFolders : InstallTestBase
{
    [Test]
    public async Task TrackedMod_KeepsItsFolder_EvenWhenTheTitleChanged()
    {
        Pipeline.InstallManually("3348894966 Old Title", "DoubleBackpack");
        await Pipeline.StateStore.SetAsync(new ModStateEntry(
            "3348894966 Old Title", "Old Title", "DoubleBackpack", new WorkshopModSource(3348894966), null, FakeClock.DefaultStart));

        var result = await Pipeline.Installer.InstallAsync(Pipeline.Stage("3348894966", "DoubleBackpack", "New Title", 3348894966));

        await Assert.That(result.Folder).IsEqualTo("3348894966 Old Title");
        await Assert.That(result.TargetReason).IsEqualTo(TargetFolderReason.Tracked);
        await Assert.That(FileSystem.Directory.Exists(ModPath("3348894966 New Title"))).IsFalse();
    }

    [Test]
    public async Task UntrackedFolderStartingWithTheId_IsAdopted()
    {
        Pipeline.InstallManually("3348894966 Double Backpack", "DoubleBackpack");

        var result = await Pipeline.Installer.InstallAsync(Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966));

        await Assert.That(result.Folder).IsEqualTo("3348894966 Double Backpack");
        await Assert.That(result.TargetReason).IsEqualTo(TargetFolderReason.AdoptedByFolderName);
        await Assert.That((await Pipeline.StateStore.LoadAsync()).Keys).IsEquivalentTo(["3348894966 Double Backpack"]);
    }

    [Test]
    public async Task FolderWithALongerId_IsNotAdopted()
    {
        Pipeline.InstallManually("33488949660 Other", "Other");

        var result = await Pipeline.Installer.InstallAsync(Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966));

        await Assert.That(result.Folder).IsEqualTo("3348894966 Double Backpack Size");
    }

    [Test]
    public async Task ManualFolderWithTheSameUniqueModName_IsAdoptedByAWorkshopItem()
    {
        Pipeline.InstallManually("ShowHunger", "NBKRedSpy_ShowHunger");

        var result = await Pipeline.Installer.InstallAsync(Pipeline.Stage("3300000000", "NBKRedSpy_ShowHunger", "Show Hunger", 3300000000));

        await Assert.That(result.Folder).IsEqualTo("ShowHunger");
        await Assert.That(result.TargetReason).IsEqualTo(TargetFolderReason.AdoptedByUniqueModName);
        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
    }

    [Test]
    public async Task FolderWithAnotherWorkshopId_IsNotAdoptedByUniqueModName()
    {
        Pipeline.InstallManually("3100000000 Show Hunger", "NBKRedSpy_ShowHunger");

        var result = await Pipeline.Installer.InstallAsync(Pipeline.Stage("3300000000", "NBKRedSpy_ShowHunger", "Show Hunger", 3300000000));

        await Assert.That(result.Folder).IsEqualTo("3300000000 Show Hunger");
        await Assert.That(Pipeline.DuplicateResolver.Conflicts.Single().OtherFolders).IsEquivalentTo(["3100000000 Show Hunger"]);
    }

    [Test]
    public async Task ArchiveInstall_UsesTheSanitizedUniqueModName()
    {
        var result = await Pipeline.Installer.InstallAsync(Pipeline.Stage("ShowHunger", "NBKRedSpy_ShowHunger"));

        await Assert.That(result.Folder).IsEqualTo("NBKRedSpy_ShowHunger");
        await Assert.That((await Pipeline.StateStore.LoadAsync())[result.Folder].Source).IsTypeOf<ArchiveModSource>();
        await Assert.That(Pipeline.DuplicateResolver.Conflicts).IsEmpty();
    }

    [Test]
    public async Task NewNameTakenByAnotherMod_GetsANumber()
    {
        Pipeline.InstallManually("Tools Pack", "SomeoneElse_Tools");

        var result = await Pipeline.Installer.InstallAsync(Pipeline.Stage("staged", "Tools:Pack"));

        await Assert.That(result.Folder).IsEqualTo("Tools Pack (2)");
        await Assert.That(FileSystem.Directory.Exists(ModPath("Tools Pack"))).IsTrue();
    }
}