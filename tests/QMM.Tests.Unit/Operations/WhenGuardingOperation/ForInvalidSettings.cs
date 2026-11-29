using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Models;
using QMM.App.Operations.Models;
using QMM.App.Operations.Services;
using QMM.Core.Operations.Models;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Operations.WhenGuardingOperation;

public class ForInvalidSettings : GuardTestBase
{
    [Test]
    public async Task RefusesAndNamesEachFailingSettingWithItsReason()
    {
        Invalidate(SettingKey.GameDataFolder, "Game data folder: not set");

        var decision = await Guard.EnsureAsync(Operation.EnableDisable);

        await Assert.That(decision).IsEqualTo(GuardDecision.Refused);
        var dialog = Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Title).IsEqualTo("Can't enable or disable mods");
        await Assert.That(dialog.Message!).Contains("• Game data folder: not set");
        await Assert.That(dialog.Buttons).IsEquivalentTo([OperationGuard.OpenSettingsButton, OperationGuard.CloseButton],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ListsEveryFailingSetting()
    {
        Invalidate(SettingKey.ModsFolder, "Mods folder: <game>/mods doesn't exist");
        Invalidate(SettingKey.SteamCmdFolder, "SteamCMD folder: not set");

        _ = await Guard.EnsureAsync(Operation.DownloadQueue);

        var message = Dialogs.Shown.Single().Message!;
        await Assert.That(message).Contains("• Mods folder: <game>/mods doesn't exist");
        await Assert.That(message).Contains("• SteamCMD folder: not set");
    }

    [Test]
    public async Task OpenSettings_OpensTheSettingsWindow()
    {
        Invalidate(SettingKey.ModsFolder, "Mods folder: not set");
        Dialogs.Answer(OperationGuard.OpenSettingsButton);

        var decision = await Guard.EnsureAsync(Operation.Remove);

        await Assert.That(decision).IsEqualTo(GuardDecision.Refused);
        await Assert.That(SettingsWindow.OpenCount).IsEqualTo(1);
    }

    [Test]
    public async Task Close_OnlyCloses()
    {
        Invalidate(SettingKey.ModsFolder, "Mods folder: not set");
        Dialogs.Answer(OperationGuard.CloseButton);

        _ = await Guard.EnsureAsync(Operation.Update);

        await Assert.That(SettingsWindow.OpenCount).IsEqualTo(0);
    }

    [Test]
    public async Task LogsTheRefusal()
    {
        Invalidate(SettingKey.GameFolder, "Game folder: not set");

        _ = await Guard.EnsureAsync(Operation.Scan);

        var entry = Logger.LatestRecord;
        await Assert.That(entry.Level).IsEqualTo(LogLevel.Information);
        await Assert.That(entry.Message).Contains("Game folder: not set");
    }
}