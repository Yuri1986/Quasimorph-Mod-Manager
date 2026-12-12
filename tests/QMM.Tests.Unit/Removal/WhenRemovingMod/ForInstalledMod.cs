using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Trash.Models;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Time.Services;
using QMM.Tests.Unit.Installation;

namespace QMM.Tests.Unit.Removal.WhenRemovingMod;

/// <summary>
/// Spec "Remove" and acceptance test 10.
/// </summary>
public class ForInstalledMod : InstallTestBase
{
    [Test]
    public async Task TheFolderIsTrashed_AndTheModLeavesOrderDisabledAndState()
    {
        var path = Pipeline.InstallManually("3348894966 Double Backpack Size", "DoubleBackpack");
        await Pipeline.StateStore.SetAsync(new ModStateEntry(
            "3348894966 Double Backpack Size", "Double Backpack Size", "DoubleBackpack",
            new WorkshopModSource(3348894966), null, FakeClock.DefaultStart));
        Pipeline.WriteModPrefs("""{ "Order": ["A", "DoubleBackpack", "B"], "Disabled": ["DoubleBackpack"] }""");

        var result = await Pipeline.Remover.RemoveAsync("3348894966 Double Backpack Size");

        await Assert.That(result.Trash.Destination).IsEqualTo(TrashDestination.SystemTrash);
        await Assert.That(result.LoadOrderUpdated).IsTrue();
        await Assert.That(Pipeline.SystemTrash.Calls).IsEquivalentTo([path]);
        var prefs = await Pipeline.ModPrefs.LoadAsync();
        await Assert.That(prefs!.Order).IsEquivalentTo(["A", "B"]);
        await Assert.That(prefs.Disabled).IsEmpty();
        await Assert.That(await Pipeline.StateStore.LoadAsync()).IsEmpty();
    }

    [Test]
    public async Task WhatTheLastUpdateCheckFound_IsForgotten()
    {
        Pipeline.InstallManually("3348894966 Double Backpack Size", "DoubleBackpack");
        Pipeline.UpdateStatuses.Apply(
            LibraryFixture.UpdateCheckFound("3348894966 Double Backpack Size", new RemoteModVersion(RemoteModVersionKind.Banned))
                with
            { Checked = new HashSet<string> { "3348894966 Double Backpack Size" } });

        await Pipeline.Remover.RemoveAsync("3348894966 Double Backpack Size");

        await Assert.That(Pipeline.UpdateStatuses.Get("3348894966 Double Backpack Size")).IsNull();
    }

    [Test]
    public async Task ManualMod_IsRemovedToo()
    {
        Pipeline.InstallManually("MCM", "Crynano_ModConfigMenu");

        var result = await Pipeline.Remover.RemoveAsync("MCM");

        await Assert.That(result.UniqueModName).IsEqualTo("Crynano_ModConfigMenu");
        await Assert.That(FileSystem.Directory.Exists(ModPath("MCM"))).IsFalse();
    }

    [Test]
    public async Task WithoutGameDataFolder_ModPrefsIsLeftAlone()
    {
        Pipeline.InstallManually("ModA", "ModA");
        const string prefs = """{ "Order": ["ModA"], "Disabled": ["ModA"] }""";
        Pipeline.WriteModPrefs(prefs);
        Pipeline.Settings.CurrentValue.GameDataFolder = null;

        var result = await Pipeline.Remover.RemoveAsync("ModA");

        await Assert.That(result.LoadOrderUpdated).IsFalse();
        await Assert.That(result.Warnings).IsEmpty();
        await Assert.That(FileSystem.Directory.Exists(ModPath("ModA"))).IsFalse();
        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).IsEqualTo(prefs);
    }

    [Test]
    public async Task AnotherFolderWithTheSameName_KeepsTheNameInOrder()
    {
        Pipeline.InstallManually("MCM", "Crynano_ModConfigMenu");
        Pipeline.InstallManually("3469678797 Mod Configuration Menu", "Crynano_ModConfigMenu");
        const string prefs = """{ "Order": ["Crynano_ModConfigMenu"], "Disabled": [] }""";
        Pipeline.WriteModPrefs(prefs);

        var result = await Pipeline.Remover.RemoveAsync("MCM");

        await Assert.That(result.LoadOrderUpdated).IsFalse();
        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).IsEqualTo(prefs);
    }

    [Test]
    public async Task MissingFolder_Throws_AndChangesNothing()
    {
        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => Pipeline.Remover.RemoveAsync("Nope"));

        await Assert.That(Pipeline.SystemTrash.Calls).IsEmpty();
    }

    [Test]
    [Arguments("..")]
    [Arguments("a/b")]
    [Arguments("a\\b")]
    public async Task APathInsteadOfAName_IsRefused(string folder)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Pipeline.Remover.RemoveAsync(folder));
    }
}