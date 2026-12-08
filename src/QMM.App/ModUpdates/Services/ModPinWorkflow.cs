using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.ModUpdates.Abstractions;
using QMM.App.Shell.Models;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.App.ModUpdates.Services;

/// <summary>
/// <see cref="IModPinWorkflow" /> over <see cref="IGitHubModPinning" /> (the stored choice), <see cref="IModUpdateCheck" />
/// (the check of an unpinned mod) and <see cref="ILibraryRefreshRequests" /> (the scan that shows it). Holds no state.
/// </summary>
public sealed class ModPinWorkflow : IModPinWorkflow
{
    /// <summary>
    /// The title of the error shown when the pin can't be changed.
    /// </summary>
    public const string PinFailedTitle = "Can't change the pin";

    /// <summary>
    /// The message shown when <c>state.json</c> records no GitHub mod in the mod's folder.
    /// </summary>
    public const string NotTrackedMessage = "QMM has no record of installing this mod from GitHub, so it can't be pinned or unpinned.";

    private readonly IGitHubModPinning _pinning;
    private readonly IModUpdateCheck _check;
    private readonly ILibraryRefreshRequests _libraryRefresh;
    private readonly IDialogService _dialogs;
    private readonly ILogger<ModPinWorkflow> _logger;

    public ModPinWorkflow(
        IGitHubModPinning pinning,
        IModUpdateCheck check,
        ILibraryRefreshRequests libraryRefresh,
        IDialogService dialogs,
        ILogger<ModPinWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(pinning);
        ArgumentNullException.ThrowIfNull(check);
        ArgumentNullException.ThrowIfNull(libraryRefresh);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _pinning = pinning;
        _check = check;
        _libraryRefresh = libraryRefresh;
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task PinAsync(InstalledMod mod, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mod);
        if (await ChangeAsync(mod, _pinning.PinAsync, cancellationToken) is not null)
        {
            _libraryRefresh.Request();
        }
    }

    /// <inheritdoc />
    public async Task UnpinAsync(InstalledMod mod, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mod);
        if (await ChangeAsync(mod, _pinning.UnpinAsync, cancellationToken) is not { } source)
        {
            return;
        }

        // The check reports its own errors; the scan shows the new status either way.
        var unpinned = mod with { Source = source, State = mod.State is { } state ? state with { Source = source } : null };
        await _check.CheckModsAsync([unpinned], CheckTrigger.Menu, progress, cancellationToken);
        _libraryRefresh.Request();
    }

    private async Task<GitHubModSource?> ChangeAsync(
        InstalledMod mod,
        Func<string, CancellationToken, Task<GitHubModSource?>> change,
        CancellationToken cancellationToken)
    {
        GitHubModSource? source;
        try
        {
            source = await change(mod.Folder, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Couldn't change the pin of {ModFolder}", mod.Folder);
            await _dialogs.ShowErrorAsync(PinFailedTitle, exception.Message);
            return null;
        }

        if (source is null)
        {
            await _dialogs.ShowErrorAsync(PinFailedTitle, NotTrackedMessage);
        }

        return source;
    }
}