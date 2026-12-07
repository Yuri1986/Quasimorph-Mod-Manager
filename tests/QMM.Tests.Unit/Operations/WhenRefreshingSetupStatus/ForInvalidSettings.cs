using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using QMM.App.Operations.Services;
using QMM.App.Operations.ViewModels;
using QMM.App.Shell.ViewModels;
using QMM.Core.Operations.Models;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Operations.WhenRefreshingSetupStatus;

public class ForInvalidSettings : OperationsTestBase
{
    private readonly SetupBannerViewModel _banner = new(new RecordingSettingsWindowOpener());
    private readonly OperationMarkersViewModel _markers = new();
    private readonly RecordingSettingsWindowOpener _settingsWindow = new();
    private Action<QmmSettings, string?>? _onChange;

    private SetupStatusMonitor CreateMonitor()
    {
        Settings.OnChange(Arg.Do<Action<QmmSettings, string?>>(listener => _onChange = listener))
            .Returns(Substitute.For<IDisposable>());
        return new SetupStatusMonitor(Settings, Preflight, Catalogue, Validation, _banner, _markers,
            _settingsWindow, new ImmediateUiDispatcher(), NullLogger<SetupStatusMonitor>.Instance);
    }

    [Test]
    public async Task ShowsTheBannerWithTheSettingNames()
    {
        Invalidate(SettingKey.SteamCmdFolder, "SteamCMD folder: not set");
        Invalidate(SettingKey.GameDataFolder, "Game data folder: not set");
        using var monitor = CreateMonitor();

        monitor.Start();
        await monitor.Refreshed;

        await Assert.That(_banner.Text)
            .IsEqualTo("Setup incomplete: Name of GameDataFolder, Name of SteamCmdFolder.");
    }

    [Test]
    public async Task MarksOnlyTheOperationsThatNeedTheSetting()
    {
        Invalidate(SettingKey.GameDataFolder, "Game data folder: not set");
        using var monitor = CreateMonitor();

        monitor.Start();
        await monitor.Refreshed;

        var marked = _markers.All.Where(marker => marker.HasWarning).Select(marker => marker.Operation);
        await Assert.That(marked).IsEquivalentTo(
        [
            Operation.EnableDisable, Operation.Reorder, Operation.CleanUpModList, Operation.LoadFailurePanel,
            Operation.OpenGameDataFolder,
        ]);
        await Assert.That(_markers[Operation.Reorder].ToolTip!).Contains("Game data folder: not set");
    }

    [Test]
    public async Task FollowsSettingsChanges()
    {
        using var monitor = CreateMonitor();
        monitor.Start();
        await monitor.Refreshed;
        await Assert.That(_banner.IsVisible).IsFalse();

        Invalidate(SettingKey.ModsFolder, "Mods folder: not set");
        _onChange!(Current, null);
        await monitor.Refreshed;

        await Assert.That(_banner.IsVisible).IsTrue();
        await Assert.That(_markers[Operation.Install].HasWarning).IsTrue();
    }

    [Test]
    public async Task HidesEverythingOnceTheSettingIsFixed()
    {
        Invalidate(SettingKey.GameFolder, "Game folder: not set");
        using var monitor = CreateMonitor();
        monitor.Start();
        await monitor.Refreshed;

        CreateValidSetup();
        _onChange!(Current, null);
        await monitor.Refreshed;

        await Assert.That(_banner.IsVisible).IsFalse();
        await Assert.That(_markers.All.Any(marker => marker.HasWarning)).IsFalse();
    }

    [Test]
    public async Task RechecksWhenTheSettingsWindowCloses()
    {
        // "Create folder" in the Settings window makes the folder without changing a setting.
        Invalidate(SettingKey.ModsFolder, "Mods folder: <game folder>/mods doesn't exist");
        using var monitor = CreateMonitor();
        monitor.Start();
        await monitor.Refreshed;
        await Assert.That(_banner.IsVisible).IsTrue();

        CreateValidSetup();
        _settingsWindow.Close();
        await monitor.Refreshed;

        await Assert.That(_banner.IsVisible).IsFalse();
        await Assert.That(_markers.All.Any(marker => marker.HasWarning)).IsFalse();
    }

    [Test]
    public async Task Dispose_StopsWatchingTheSettingsWindow()
    {
        var monitor = CreateMonitor();
        monitor.Start();
        await monitor.Refreshed;
        monitor.Dispose();

        Invalidate(SettingKey.ModsFolder, "Mods folder: not set");
        _settingsWindow.Close();
        await monitor.Refreshed;

        await Assert.That(_banner.IsVisible).IsFalse();
    }

    [Test]
    public async Task Dispose_StopsFollowingChanges()
    {
        var subscription = Substitute.For<IDisposable>();
        Settings.OnChange(Arg.Any<Action<QmmSettings, string?>>()).Returns(subscription);
        var monitor = new SetupStatusMonitor(Settings, Preflight, Catalogue, Validation, _banner, _markers,
            _settingsWindow, new ImmediateUiDispatcher(), NullLogger<SetupStatusMonitor>.Instance);
        monitor.Start();
        await monitor.Refreshed;

        monitor.Dispose();

        subscription.Received(1).Dispose();
    }
}