using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.ModUpdates.Abstractions;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Shell.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;

namespace QMM.App.ModUpdates.Services;

/// <summary>
/// <see cref="IModUpdateWorkflow" />: each command's guard, questions and messages, over <see cref="IModUpdateCheck" />
/// (scan, check and its errors) and <see cref="IModUpdateRun" /> (the updates and their report). Holds no state: the
/// caller (<c>ModUpdatesViewModel</c>) runs one command at a time.
/// </summary>
public sealed class ModUpdateWorkflow : IModUpdateWorkflow
{
    /// <summary>
    /// The title of the message shown when nothing is outdated.
    /// </summary>
    public const string UpToDateTitle = "Mod updates";

    /// <summary>
    /// The message shown when nothing is outdated.
    /// </summary>
    public const string UpToDateMessage = "All mods are up to date.";

    /// <summary>
    /// The title of the Sync all unknown question and messages.
    /// </summary>
    public const string SyncTitle = "Sync all unknown";

    /// <summary>
    /// The title of the question asked after the first-run wizard when it found mods with an unknown baseline.
    /// </summary>
    public const string FoundModsTitle = "Existing mods found";

    /// <summary>
    /// The button of that question that syncs every one of them.
    /// </summary>
    public const string SyncAllButton = "Yes, sync all";

    /// <summary>
    /// The button of that question that leaves them to the user.
    /// </summary>
    public const string ChooseMyselfButton = "No, I'll choose";

    private readonly IOperationGuard _guard;
    private readonly IOperationPreflight _preflight;
    private readonly ILibraryLoader _loader;
    private readonly IModUpdateCheck _check;
    private readonly IModUpdateRun _run;
    private readonly IModUpdatePrompt _prompt;
    private readonly IDialogService _dialogs;
    private readonly ILogger<ModUpdateWorkflow> _logger;

    public ModUpdateWorkflow(
        IOperationGuard guard,
        IOperationPreflight preflight,
        ILibraryLoader loader,
        IModUpdateCheck check,
        IModUpdateRun run,
        IModUpdatePrompt prompt,
        IDialogService dialogs,
        ILogger<ModUpdateWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(preflight);
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(check);
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _guard = guard;
        _preflight = preflight;
        _loader = loader;
        _check = check;
        _run = run;
        _prompt = prompt;
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task CheckOnStartupAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var check = await _preflight.CheckAsync(Operation.CheckForModUpdates, cancellationToken);
        if (!check.CanStart)
        {
            _logger.LogInformation("Skipped the startup mod update check: its settings are invalid");
            return;
        }

        var result = await _check.CheckAsync(CheckTrigger.Startup, progress, cancellationToken);
        if (result is { Updates.Count: > 0 })
        {
            await PromptAndUpdateAsync(result.Updates, progress, cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task CheckAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        if (await _guard.EnsureAsync(Operation.CheckForModUpdates, cancellationToken) != GuardDecision.Proceed)
        {
            return;
        }

        var result = await _check.CheckAsync(CheckTrigger.Menu, progress, cancellationToken);
        if (result is null)
        {
            return;
        }

        if (result.Updates.Count > 0)
        {
            await PromptAndUpdateAsync(result.Updates, progress, cancellationToken);
        }
        else if (result.Errors.Count == 0)
        {
            await _dialogs.ShowMessageAsync(UpToDateTitle, UpToDateMessage);
        }
    }

    /// <inheritdoc />
    public async Task UpdateAllAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        // The Update operation needs everything the check needs, and the game closed.
        if (await _guard.EnsureAsync(Operation.Update, cancellationToken) != GuardDecision.Proceed)
        {
            return;
        }

        var result = await _check.CheckAsync(CheckTrigger.Menu, progress, cancellationToken);
        if (result is null)
        {
            return;
        }

        if (result.Updates.Count > 0)
        {
            await _run.RunAsync([.. result.Updates.Select(update => update.Mod)], "Updating mods", progress, cancellationToken);
        }
        else if (result.Errors.Count == 0)
        {
            await _dialogs.ShowMessageAsync(UpToDateTitle, UpToDateMessage);
        }
    }

    /// <inheritdoc />
    public Task UpdateAsync(IReadOnlyList<InstalledMod> mods, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);
        return GuardedUpdateAsync(Operation.Update, mods, "Updating mods", progress, cancellationToken);
    }

    /// <inheritdoc />
    public Task SyncAsync(IReadOnlyList<InstalledMod> mods, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);
        return GuardedUpdateAsync(Operation.SyncUnknown, mods, "Syncing mods", progress, cancellationToken);
    }

    /// <inheritdoc />
    public async Task SyncAllUnknownAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        if (await _guard.EnsureAsync(Operation.SyncUnknown, cancellationToken) != GuardDecision.Proceed)
        {
            return;
        }

        var unknown = await ScanUnknownBaselinesAsync(
            async exception =>
            {
                _logger.LogError(exception, "Couldn't scan the mods folder before syncing");
                await _dialogs.ShowErrorAsync(SyncTitle, exception.Message);
            },
            cancellationToken);
        if (unknown is null)
        {
            return;
        }

        if (unknown.Count == 0)
        {
            await _dialogs.ShowMessageAsync(SyncTitle, "No mod has an unknown baseline.");
            return;
        }

        var message = string.Create(
            CultureInfo.CurrentCulture,
            $"{unknown.Count} Workshop mods have an unknown baseline. Sync downloads each from the Workshop again and reinstalls it into its folder (keeping your config files), so QMM knows which version is installed.");
        if (await _dialogs.ConfirmAsync(SyncTitle, message, "Sync", "Cancel"))
        {
            await _run.RunAsync(unknown, "Syncing mods", progress, cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task OfferSyncAfterSetupAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        // Without SteamCMD (skipped in the wizard) the sync can't run; the banner and the rows' status explain it.
        var check = await _preflight.CheckAsync(Operation.SyncUnknown, cancellationToken);
        if (check.InvalidSettings.Count > 0)
        {
            _logger.LogInformation("Didn't offer to sync the existing mods after the first-run wizard: their settings are invalid");
            return;
        }

        var unknown = await ScanUnknownBaselinesAsync(
            exception =>
            {
                // Quiet, like the other startup work: the library's own scan shows what went wrong.
                _logger.LogWarning(exception, "Couldn't scan the mods folder to offer syncing the existing mods");
                return Task.CompletedTask;
            },
            cancellationToken);
        if (unknown is not { Count: > 0 })
        {
            return;
        }

        var message = string.Create(
            CultureInfo.CurrentCulture,
            $"QMM found {unknown.Count} Workshop mods that were installed without it, so it doesn't know which version each one is. Sync them all now? QMM downloads each from the Workshop again and reinstalls it into its folder (keeping your config files). This may take some time.\n\nYou can also sync them later, one by one with Sync or all with More → Sync all unknown.");
        var syncAll = await _dialogs.ConfirmAsync(FoundModsTitle, message, SyncAllButton, ChooseMyselfButton);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Found {Count} mods with an unknown baseline after the first-run wizard; the user chose {Choice}",
                unknown.Count,
                syncAll ? "to sync them all" : "to sync them by hand");
        }

        if (syncAll)
        {
            await GuardedUpdateAsync(Operation.SyncUnknown, unknown, "Syncing mods", progress, cancellationToken);
        }
    }

    // Scans the mods folder and returns the Workshop mods with an unknown baseline, or null when the scan failed and
    // scanFailed has reported it. Cancellation isn't a failure: it propagates.
    private async Task<List<InstalledMod>?> ScanUnknownBaselinesAsync(Func<Exception, Task> scanFailed, CancellationToken cancellationToken)
    {
        LibrarySnapshot snapshot;
        try
        {
            snapshot = await _loader.LoadAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await scanFailed(exception);
            return null;
        }

        return [.. snapshot.Mods.Where(mod => mod.Source is WorkshopModSource { Pinned: false } && mod.State?.TimeUpdated is null)];
    }

    private async Task PromptAndUpdateAsync(
        IReadOnlyList<ModUpdateCandidate> updates,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var chosen = await _prompt.ChooseAsync(updates);
        if (chosen.Count > 0)
        {
            await GuardedUpdateAsync(Operation.Update, [.. chosen.Select(update => update.Mod)], "Updating mods", progress, cancellationToken);
        }
    }

    private async Task GuardedUpdateAsync(
        Operation operation,
        IReadOnlyList<InstalledMod> mods,
        string activity,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        if (mods.Count > 0 && await _guard.EnsureAsync(operation, cancellationToken) == GuardDecision.Proceed)
        {
            await _run.RunAsync(mods, activity, progress, cancellationToken);
        }
    }
}