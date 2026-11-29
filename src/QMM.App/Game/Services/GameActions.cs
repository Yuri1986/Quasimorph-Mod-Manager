using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Game.Abstractions;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Shell.Abstractions;
using QMM.Core.GameLaunch.Abstractions;
using QMM.Core.GameLaunch.Exceptions;
using QMM.Core.Operations.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.App.Game.Services;

/// <summary>
/// <see cref="IGameActions" /> on the saved settings.
/// </summary>
public sealed class GameActions(
    IOperationGuard guard,
    IGameLauncher launcher,
    IFolderOpener folders,
    IOptionsMonitor<QmmSettings> settings,
    IModsFolderResolver modsFolderResolver,
    IDialogService dialogs,
    ILogger<GameActions> logger) : IGameActions
{
    /// <inheritdoc />
    public async Task LaunchGameAsync()
    {
        if (await guard.EnsureAsync(Operation.Launch) != GuardDecision.Proceed)
        {
            return;
        }

        try
        {
            await launcher.LaunchAsync();
        }
        catch (GameLaunchException exception)
        {
            logger.LogError(exception, "Couldn't launch the game");
            await dialogs.ShowErrorAsync("Can't launch the game", exception.Message, ["Close"]);
        }
    }

    /// <inheritdoc />
    public async Task OpenModsFolderAsync()
    {
        if (await guard.EnsureAsync(Operation.OpenModsFolder) == GuardDecision.Proceed
            && modsFolderResolver.Resolve(settings.CurrentValue) is { } folder)
        {
            await folders.OpenAsync(folder, "the mods folder");
        }
    }

    /// <inheritdoc />
    public async Task OpenGameDataFolderAsync()
    {
        if (await guard.EnsureAsync(Operation.OpenGameDataFolder) == GuardDecision.Proceed
            && settings.CurrentValue.GameDataFolder is { } folder)
        {
            await folders.OpenAsync(folder, "the game data folder");
        }
    }
}