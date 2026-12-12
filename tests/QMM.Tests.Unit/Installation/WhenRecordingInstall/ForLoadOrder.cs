using NSubstitute;

using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModPrefs.Models;

namespace QMM.Tests.Unit.Installation.WhenRecordingInstall;

/// <summary>
/// The installed mod's place in the game's load order: appended once, and inactive only in a new folder.
/// </summary>
public class ForLoadOrder : InstallBookkeeperTestBase
{
    [Test]
    public async Task TheModAlreadyInTheLoadOrder_IsNotAddedAgain()
    {
        Func<ModLoadOrder, ModLoadOrder>? change = null;
        ModPrefs.UpdateAsync(Arg.Do<Func<ModLoadOrder, ModLoadOrder>>(given => change = given), Arg.Any<CancellationToken>())
            .Returns(ModPrefsUpdate.Changed(new ModLoadOrder([], [])));

        await Bookkeeper.RecordAsync(ModsFolder, Entry, TargetFolderReason.New, []);

        await Assert.That(change!(new ModLoadOrder(["NiceMod"], [])).Order).IsEquivalentTo(["NiceMod"]);
        await Assert.That(change!(new ModLoadOrder(["Other"], [])).Order)
            .IsEquivalentTo(["Other", "NiceMod"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(TargetFolderReason.New, true)]
    [Arguments(TargetFolderReason.ReinstalledInPlace, true)]
    [Arguments(TargetFolderReason.Tracked, false)]
    [Arguments(TargetFolderReason.AdoptedByFolderName, false)]
    [Arguments(TargetFolderReason.AdoptedByUniqueModName, false)]
    public async Task ANameNewToTheLoadOrder_IsInactive_OnlyInANewFolder(TargetFolderReason reason, bool disabled)
    {
        Func<ModLoadOrder, ModLoadOrder>? change = null;
        ModPrefs.UpdateAsync(Arg.Do<Func<ModLoadOrder, ModLoadOrder>>(given => change = given), Arg.Any<CancellationToken>())
            .Returns(ModPrefsUpdate.Changed(new ModLoadOrder([], [])));

        await Bookkeeper.RecordAsync(ModsFolder, Entry, reason, []);

        await Assert.That(change!(new ModLoadOrder(["Other"], [])).Disabled.Contains("NiceMod")).IsEqualTo(disabled);
    }
}