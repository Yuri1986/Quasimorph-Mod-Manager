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

        LibrarySnapshot snapshot;
        try
        {
            snapshot = await _loader.LoadAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Couldn't scan the mods folder before syncing");
            await _dialogs.ShowErrorAsync(SyncTitle, exception.Message);
            return;
        }

        var unknown = snapshot.Mods
            .Where(mod => mod.Source is WorkshopModSource && mod.State?.TimeUpdated is null)
            .ToList();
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