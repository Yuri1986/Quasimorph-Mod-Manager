using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Abstractions;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IModListCleanUpWorkflow" /> on <see cref="ILibraryLoader" />, <see cref="ILoadOrderService" />, the
/// operation guard and <see cref="IDialogService" />.
/// </summary>
public sealed class ModListCleanUpWorkflow : IModListCleanUpWorkflow
{
    private const string Title = "Clean up mod list";
    private const string ErrorTitle = "Can't clean up the mod list";

    private readonly ILibraryLoader _loader;
    private readonly ILoadOrderService _loadOrderService;
    private readonly IOperationGuard _guard;
    private readonly IOperationTracker _tracker;
    private readonly IDialogService _dialogs;
    private readonly ILogger<ModListCleanUpWorkflow> _logger;

    public ModListCleanUpWorkflow(
        ILibraryLoader loader,
        ILoadOrderService loadOrderService,
        IOperationGuard guard,
        IOperationTracker tracker,
        IDialogService dialogs,
        ILogger<ModListCleanUpWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(loadOrderService);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _loader = loader;
        _loadOrderService = loadOrderService;
        _guard = guard;
        _tracker = tracker;
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> CanStartAsync(bool hasUnsavedChanges)
    {
        if (hasUnsavedChanges)
        {
            await _dialogs.ShowMessageAsync(
                Title,
                "Save or restore your changes to the Active list first: Clean up writes modprefs.json at once.");
            return false;
        }

        return await _guard.EnsureAsync(Operation.CleanUpModList) == GuardDecision.Proceed;
    }

    /// <inheritdoc />
    public async Task CleanUpAsync(Action<LibrarySnapshot> show)
    {
        ArgumentNullException.ThrowIfNull(show);
        try
        {
            using (_tracker.Begin("Cleaning up the mod list"))
            {
                var snapshot = await _loader.LoadAsync();
                if (snapshot.Mods.Count == 0)
                {
                    // A missing or unplugged mods folder would otherwise empty the whole load order.
                    show(snapshot);
                    await _dialogs.ShowErrorAsync(
                        ErrorTitle,
                        "No mods were found in the mods folder, so the mod list was left as it is.");
                    return;
                }

                var result = await _loadOrderService.CleanUpAsync(snapshot.Mods);
                show(snapshot with { LoadOrder = result.LoadOrder ?? snapshot.LoadOrder });
                if (result.LoadOrder is not null)
                {
                    await _dialogs.ShowMessageAsync(
                        Title,
                        result.Removed.Count == 0
                            ? "Every entry in the mod list belongs to an installed mod. Nothing was changed."
                            : $"Removed {result.Removed.Count} entries for mods that aren't installed: {string.Join(", ", result.Removed)}.");
                }
            }
        }
        catch (Exception exception) when (exception is ModPrefsUnreadableException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Cleaning up the mod list failed");
            await _dialogs.ShowErrorAsync(ErrorTitle, exception.Message);
        }
    }
}