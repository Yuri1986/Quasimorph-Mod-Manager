using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Abstractions;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IStagedOrderEditor" /> over <see cref="IStagedLoadOrder" /> and <see cref="ILoadOrderStaging" />, with
/// <see cref="ILoadOrderSorter" /> for auto-sort and <see cref="ILoadOrderService" /> for Save. Transient: it keeps
/// no state of its own (the staged load order is the shared singleton).
/// </summary>
public sealed class StagedOrderEditor : IStagedOrderEditor
{
    private readonly IStagedLoadOrder _stagedOrder;
    private readonly ILoadOrderStaging _staging;
    private readonly ILoadOrderSorter _sorter;
    private readonly ILoadOrderService _loadOrderService;
    private readonly IOperationGuard _guard;
    private readonly IOperationTracker _tracker;
    private readonly IDialogService _dialogs;
    private readonly ILogger<StagedOrderEditor> _logger;

    public StagedOrderEditor(
        IStagedLoadOrder stagedOrder,
        ILoadOrderStaging staging,
        ILoadOrderSorter sorter,
        ILoadOrderService loadOrderService,
        IOperationGuard guard,
        IOperationTracker tracker,
        IDialogService dialogs,
        ILogger<StagedOrderEditor> logger)
    {
        ArgumentNullException.ThrowIfNull(stagedOrder);
        ArgumentNullException.ThrowIfNull(staging);
        ArgumentNullException.ThrowIfNull(sorter);
        ArgumentNullException.ThrowIfNull(loadOrderService);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _stagedOrder = stagedOrder;
        _staging = staging;
        _sorter = sorter;
        _loadOrderService = loadOrderService;
        _guard = guard;
        _tracker = tracker;
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <inheritdoc />
    public void Activate(IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        _stagedOrder.Edit(order => _staging.Activate(order, _stagedOrder.Installed, names));
    }

    /// <inheritdoc />
    public void Deactivate(IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        _stagedOrder.Edit(order => _staging.Deactivate(order, names));
    }

    /// <inheritdoc />
    public void MoveTo(string name, string anchor)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(anchor);
        _stagedOrder.Edit(order => _staging.MoveTo(order, _stagedOrder.Installed, name, anchor));
    }

    /// <inheritdoc />
    public void MoveBy(string name, int offset)
    {
        ArgumentNullException.ThrowIfNull(name);
        _stagedOrder.Edit(order => _staging.Move(order, _stagedOrder.Installed, name, offset));
    }

    /// <inheritdoc />
    public void StageActiveOrder(IReadOnlyList<string> activeOrder)
    {
        ArgumentNullException.ThrowIfNull(activeOrder);
        _stagedOrder.Edit(order => _staging.ApplyActive(order, _stagedOrder.Installed, activeOrder));
    }

    /// <inheritdoc />
    public async Task AutoSortAsync(IReadOnlyList<InstalledMod> installedMods)
    {
        ArgumentNullException.ThrowIfNull(installedMods);
        if (_stagedOrder.ToSave() is not { } current)
        {
            return;
        }

        var result = _sorter.Sort(current.Order, installedMods);
        if (result.HasCycles)
        {
            await _dialogs.ShowErrorAsync(
                "Can't auto-sort the load order",
                "These mods depend on each other in a circle, so no load order can put each one after its "
                    + "dependencies. Nothing was changed.\n\n"
                    + string.Join("\n", result.Cycles)
                    + "\n\n(\"A → B\" means A depends on B.)");
            return;
        }

        var before = _stagedOrder.ActiveNames;
        _stagedOrder.Edit(order => _staging.Reorder(order, _stagedOrder.Installed, result.Order));
        if (_stagedOrder.ActiveNames.SequenceEqual(before, StringComparer.Ordinal))
        {
            await _dialogs.ShowMessageAsync(
                "Auto-sort",
                "The load order already puts every mod after its dependencies. Nothing was changed.");
        }
        else
        {
            _logger.LogInformation("Auto-sorted the staged load order");
        }
    }

    /// <inheritdoc />
    public async Task<bool> SaveAsync(Action saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        if (!_stagedOrder.HasChanges)
        {
            return true;
        }

        // Only the current mod list is out of date (a mod of it was removed): modprefs.json already matches, so Save
        // only writes the list.
        if (!_stagedOrder.HasOrderChanges)
        {
            saved();
            return true;
        }

        if (await _guard.EnsureAsync(Operation.EnableDisable) != GuardDecision.Proceed
            || _stagedOrder.Staged is not { } basis
            || _stagedOrder.ToSave() is not { } toSave)
        {
            return false;
        }

        // Errors are shown after the tracked step ended, so the busy indicator doesn't run while they wait for the user.
        ModLoadOrder? written;
        try
        {
            using (_tracker.Begin("Saving the load order"))
            {
                written = await _loadOrderService.SaveAsync(toSave);
                if (written is not null)
                {
                    // basis: edits staged while the file was written stay staged.
                    _stagedOrder.MarkSaved(written, basis);
                    saved();
                }
            }
        }
        catch (Exception exception) when (exception is ModPrefsUnreadableException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Saving the load order failed");
            await _dialogs.ShowErrorAsync("Can't save the load order", exception.Message);
            return false;
        }

        if (written is null)
        {
            await _dialogs.ShowErrorAsync(
                "Can't save the load order",
                "The game data folder isn't set, so modprefs.json can't be written.");
            return false;
        }

        return true;
    }
}