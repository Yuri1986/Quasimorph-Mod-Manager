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
public sealed class GameActions : IGameActions
{
    private readonly IOperationGuard _guard;
    private readonly IGameLauncher _launcher;
    private readonly IFolderOpener _folders;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly IModsFolderResolver _modsFolderResolver;
    private readonly IDialogService _dialogs;
    private readonly ILogger<GameActions> _logger;

    public GameActions(
        IOperationGuard guard,
        IGameLauncher launcher,
        IFolderOpener folders,
        IOptionsMonitor<QmmSettings> settings,
        IModsFolderResolver modsFolderResolver,
        IDialogService dialogs,
        ILogger<GameActions> logger)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(folders);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(modsFolderResolver);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _guard = guard;
        _launcher = launcher;
        _folders = folders;
        _settings = settings;
        _modsFolderResolver = modsFolderResolver;
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task LaunchGameAsync()
    {
        if (await _guard.EnsureAsync(Operation.Launch) != GuardDecision.Proceed)
        {
            return;
        }

        try
        {
            await _launcher.LaunchAsync();
        }
        catch (GameLaunchException exception)
        {
            _logger.LogError(exception, "Couldn't launch the game");
            await _dialogs.ShowErrorAsync("Can't launch the game", exception.Message, ["Close"]);
        }
    }

    /// <inheritdoc />
    public async Task OpenModsFolderAsync()
    {
        if (await _guard.EnsureAsync(Operation.OpenModsFolder) == GuardDecision.Proceed
            && _modsFolderResolver.Resolve(_settings.CurrentValue) is { } folder)
        {
            await _folders.OpenAsync(folder, "the mods folder");
        }
    }

    /// <inheritdoc />
    public async Task OpenGameDataFolderAsync()
    {
        if (await _guard.EnsureAsync(Operation.OpenGameDataFolder) == GuardDecision.Proceed
            && _settings.CurrentValue.GameDataFolder is { } folder)
        {
            await _folders.OpenAsync(folder, "the game data folder");
        }
    }
}