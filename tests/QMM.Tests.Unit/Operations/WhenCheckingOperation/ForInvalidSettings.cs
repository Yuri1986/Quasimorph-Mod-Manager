using NSubstitute;

using QMM.Core.Operations.Models;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Operations.WhenCheckingOperation;

public class ForInvalidSettings : OperationsTestBase
{
    [Test]
    public async Task CannotStartAndListsTheFailingSettingsInCatalogueOrder()
    {
        Invalidate(SettingKey.GameDataFolder, "Game data folder: not set");
        Invalidate(SettingKey.ModsFolder, "Mods folder: x doesn't exist");

        var result = await Preflight.CheckAsync(Operation.Reorder, CancellationToken.None);

        await Assert.That(result.CanStart).IsFalse();
        await Assert.That(result.InvalidSettings.Select(r => r.Reason!))
            .IsEquivalentTo(["Mods folder: x doesn't exist", "Game data folder: not set"],
                TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task IgnoresInvalidSettingsTheOperationDoesNotNeed()
    {
        Invalidate(SettingKey.GameDataFolder, "Game data folder: not set");

        var result = await Preflight.CheckAsync(Operation.Install, CancellationToken.None);

        await Assert.That(result.CanStart).IsTrue();
    }

    [Test]
    public async Task DoesNotLookForTheGame()
    {
        Invalidate(SettingKey.GameFolder, "Game folder: not set");
        StartGame();

        var result = await Preflight.CheckAsync(Operation.Remove, CancellationToken.None);

        await Assert.That(result.RunningGame).IsNull();
        await GameDetector.DidNotReceiveWithAnyArgs().FindRunningGameAsync(default!, default);
    }

    [Test]
    public async Task ChecksTheCurrentSettings()
    {
        _ = await Preflight.CheckAsync(Operation.Scan, CancellationToken.None);

        Validation.Received().Validate(Current, SettingKey.GameFolder, SettingKey.ModsFolder);
    }

    [Test]
    public async Task RequiredSettings_ListsOnlyTheInvalidOnes()
    {
        Invalidate(SettingKey.SteamCmdFolder, "SteamCMD folder: not set");
        Invalidate(SettingKey.LogFolder, "Log folder: nope");

        var invalid = Preflight.CheckRequiredSettings();

        await Assert.That(invalid.Select(r => r.Key)).IsEquivalentTo([SettingKey.SteamCmdFolder]);
    }
}