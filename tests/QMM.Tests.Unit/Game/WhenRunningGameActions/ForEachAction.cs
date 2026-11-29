using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using QMM.App.Game.Services;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.Core.GameLaunch.Abstractions;
using QMM.Core.GameLaunch.Exceptions;
using QMM.Core.Operations.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Game.WhenRunningGameActions;

public class ForEachAction
{
    private static readonly string GameFolder = Path.Combine(Path.GetTempPath(), "qmm-actions", "Quasimorph");
    private static readonly string DataFolder = Path.Combine(Path.GetTempPath(), "qmm-actions", "LocalLow");

    private readonly IOperationGuard _guard = Substitute.For<IOperationGuard>();
    private readonly IGameLauncher _launcher = Substitute.For<IGameLauncher>();
    private readonly RecordingFolderOpener _folders = new();
    private readonly RecordingDialogService _dialogs = new();
    private readonly IModsFolderResolver _resolver = Substitute.For<IModsFolderResolver>();
    private readonly IOptionsMonitor<QmmSettings> _settings = Substitute.For<IOptionsMonitor<QmmSettings>>();

    public ForEachAction()
    {
        _settings.CurrentValue.Returns(new QmmSettings { GameFolder = GameFolder, GameDataFolder = DataFolder });
        _resolver.Resolve(Arg.Any<QmmSettings>()).Returns(Path.Combine(GameFolder, "mods"));
        _guard.EnsureAsync(Arg.Any<Operation>(), Arg.Any<CancellationToken>()).Returns(GuardDecision.Proceed);
    }

    private GameActions CreateActions() =>
        new(_guard, _launcher, _folders, _settings, _resolver, _dialogs, NullLogger<GameActions>.Instance);

    [Test]
    public async Task LaunchGame_IsGuardedThenLaunches()
    {
        await CreateActions().LaunchGameAsync();

        await _guard.Received(1).EnsureAsync(Operation.Launch, Arg.Any<CancellationToken>());
        await _launcher.Received(1).LaunchAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task LaunchGame_RefusedByTheGuard_DoesNothing()
    {
        _guard.EnsureAsync(Operation.Launch, Arg.Any<CancellationToken>()).Returns(GuardDecision.Refused);

        await CreateActions().LaunchGameAsync();

        await _launcher.DidNotReceive().LaunchAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task LaunchGame_Failing_ShowsWhy()
    {
        _launcher.LaunchAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new GameLaunchException("Set a Launch command in the settings.")));

        await CreateActions().LaunchGameAsync();

        var dialog = _dialogs.Shown.Single();
        await Assert.That(dialog.Title).IsEqualTo("Can't launch the game");
        await Assert.That(dialog.Message).IsEqualTo("Set a Launch command in the settings.");
    }

    [Test]
    public async Task OpenModsFolder_OpensTheResolvedFolder()
    {
        await CreateActions().OpenModsFolderAsync();

        await _guard.Received(1).EnsureAsync(Operation.OpenModsFolder, Arg.Any<CancellationToken>());
        await Assert.That(_folders.Opened).IsEquivalentTo([Path.Combine(GameFolder, "mods")]);
    }

    [Test]
    public async Task OpenGameDataFolder_OpensTheSetting()
    {
        await CreateActions().OpenGameDataFolderAsync();

        await _guard.Received(1).EnsureAsync(Operation.OpenGameDataFolder, Arg.Any<CancellationToken>());
        await Assert.That(_folders.Opened).IsEquivalentTo([DataFolder]);
    }

    [Test]
    public async Task OpenFolder_RefusedByTheGuard_OpensNothing()
    {
        _guard.EnsureAsync(Arg.Any<Operation>(), Arg.Any<CancellationToken>()).Returns(GuardDecision.Refused);

        await CreateActions().OpenModsFolderAsync();
        await CreateActions().OpenGameDataFolderAsync();

        await Assert.That(_folders.Opened).IsEmpty();
    }
}