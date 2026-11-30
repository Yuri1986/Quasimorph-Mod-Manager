using QMM.Core.Operations.Models;
using QMM.Core.Operations.Services;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Operations.WhenLookingUpRequirements;

public class ForEveryOperation
{
    private readonly OperationRequirementsCatalogue _catalogue = new();

    public static IEnumerable<Operation> Operations() => Enum.GetValues<Operation>();

    [Test]
    [MethodDataSource(nameof(Operations))]
    public async Task HasAnEntryWithAnAction(Operation operation)
    {
        var requirements = _catalogue.Get(operation);

        await Assert.That(requirements.Operation).IsEqualTo(operation);
        await Assert.That(requirements.Action).IsNotEmpty();
        await Assert.That(requirements.Settings).IsNotEmpty();
    }

    [Test]
    [MethodDataSource(nameof(Operations))]
    public async Task NeedsTheProcessNamesExactlyWhenTheGameMustBeClosed(Operation operation)
    {
        var requirements = _catalogue.Get(operation);

        await Assert.That(requirements.Settings.Contains(SettingKey.GameProcessNames))
            .IsEqualTo(requirements.RequiresGameClosed);
    }

    [Test]
    public async Task RuleFive_OperationsThatChangeModsNeedTheGameClosed()
    {
        var closed = Operations().Where(operation => _catalogue.Get(operation).RequiresGameClosed);

        await Assert.That(closed).IsEquivalentTo(
        [
            Operation.Install, Operation.DownloadQueue, Operation.Update, Operation.SyncUnknown, Operation.EnableDisable,
            Operation.Reorder, Operation.CleanUpModList, Operation.Remove,
        ]);
    }

    [Test]
    public async Task AcceptanceTestTwo_OnlyLoadOrderWorkNeedsTheGameDataFolder()
    {
        var needGameData = Operations()
            .Where(operation => _catalogue.Get(operation).Settings.Contains(SettingKey.GameDataFolder));

        await Assert.That(needGameData).IsEquivalentTo(
        [
            Operation.EnableDisable, Operation.Reorder, Operation.CleanUpModList, Operation.LoadFailurePanel,
            Operation.OpenGameDataFolder,
        ]);
    }

    [Test]
    public async Task AcceptanceTestThree_InstallUpdateAndRemoveNeedTheModsFolder()
    {
        foreach (var operation in (Operation[])[Operation.Install, Operation.Update, Operation.Remove])
        {
            await Assert.That(_catalogue.Get(operation).Settings).Contains(SettingKey.ModsFolder);
        }
    }

    [Test]
    public async Task AcceptanceTestFour_TheDownloadQueueNeedsSteamCmd()
    {
        await Assert.That(_catalogue.Get(Operation.DownloadQueue).Settings).Contains(SettingKey.SteamCmdFolder);
    }

    [Test]
    public async Task RequiredSettings_AreTheUnionInKeyOrder()
    {
        await Assert.That(_catalogue.RequiredSettings).IsEquivalentTo(
            [
                SettingKey.GameFolder, SettingKey.ModsFolder, SettingKey.GameDataFolder, SettingKey.SteamCmdFolder,
                SettingKey.GameProcessNames,
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task UnknownOperation_IsRefused()
    {
        await Assert.That(() => _catalogue.Get((Operation)999)).Throws<ArgumentOutOfRangeException>();
    }
}