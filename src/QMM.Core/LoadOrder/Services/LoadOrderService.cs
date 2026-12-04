using Microsoft.Extensions.Logging;

using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Abstractions;
using QMM.Core.LoadOrder.Models;
using QMM.Core.ModPrefs.Abstractions;

namespace QMM.Core.LoadOrder.Services;

/// <summary>
/// <see cref="ILoadOrderService" />: each edit runs inside <see cref="IModPrefsStore.UpdateAsync" />, and the order it
/// produced is returned.
/// </summary>
public sealed class LoadOrderService(
    IModPrefsStore modPrefs,
    ILoadOrderEditor editor,
    ILoadOrderSorter sorter,
    ILogger<LoadOrderService> logger) : ILoadOrderService
{
    /// <inheritdoc />
    public async Task<ModLoadOrder?> SetEnabledAsync(string uniqueModName, bool enabled, CancellationToken cancellationToken = default)
    {
        var result = await UpdateAsync(current => editor.SetEnabled(current, uniqueModName, enabled), cancellationToken);
        if (result is null || !logger.IsEnabled(LogLevel.Information))
        {
            return result;
        }

        if (enabled)
        {
            logger.LogInformation("Enabled {UniqueModName}", uniqueModName);
        }
        else
        {
            logger.LogInformation("Disabled {UniqueModName}", uniqueModName);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<ModLoadOrder?> MoveAsync(
        string uniqueModName,
        string anchor,
        LoadOrderPlacement placement,
        CancellationToken cancellationToken = default)
    {
        var result = await UpdateAsync(current => editor.Move(current, uniqueModName, anchor, placement), cancellationToken);
        if (result is not null && logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "Moved {UniqueModName} {Placement} {Anchor}, to load position {Position}",
                uniqueModName,
                placement == LoadOrderPlacement.After ? "after" : "before",
                anchor,
                IndexOf(result.Order, uniqueModName) + 1);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<AutoSortResult> AutoSortAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);

        IReadOnlyList<DependencyCycle> cycles = [];
        var changed = false;
        var result = await UpdateAsync(
            current =>
            {
                var sort = sorter.Sort(current.Order, mods);
                cycles = sort.Cycles;
                changed = !sort.HasCycles && !sort.Order.SequenceEqual(current.Order, StringComparer.Ordinal);
                return sort.HasCycles ? current : current with { Order = sort.Order };
            },
            cancellationToken);

        if (result is null)
        {
            return new AutoSortResult(null, [], false);
        }

        if (cycles.Count > 0)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning("Auto-sort changed nothing: circular dependencies {Cycles}", string.Join("; ", cycles));
            }
        }
        else if (changed)
        {
            logger.LogInformation("Auto-sorted the load order");
        }
        else
        {
            logger.LogInformation("Auto-sort: the load order was already sorted");
        }

        return new AutoSortResult(result, cycles, changed);
    }

    /// <inheritdoc />
    public async Task<CleanUpResult> CleanUpAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);

        var installed = new HashSet<string>(mods.Select(mod => mod.UniqueModName).OfType<string>(), StringComparer.Ordinal);
        IReadOnlyList<string> removed = [];
        var result = await UpdateAsync(
            current =>
            {
                removed = [.. current.Order.Concat(current.Disabled).Where(name => !installed.Contains(name)).Distinct(StringComparer.Ordinal)];
                return editor.CleanUp(current, installed);
            },
            cancellationToken);

        if (result is null)
        {
            return new CleanUpResult(null, []);
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "Cleaned up the mod list: removed {RemovedCount} entries for mods that aren't installed ({Removed})",
                removed.Count,
                string.Join(", ", removed));
        }

        return new CleanUpResult(result, removed);
    }

    /// <inheritdoc />
    public async Task<ModLoadOrder?> SaveAsync(ModLoadOrder loadOrder, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(loadOrder);

        var result = await UpdateAsync(_ => loadOrder, cancellationToken);
        if (result is not null && logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "Saved the load order: {Order} (disabled: {Disabled})",
                string.Join(", ", result.Order),
                string.Join(", ", result.Disabled));
        }

        return result;
    }

    private static int IndexOf(IReadOnlyList<string> order, string name)
    {
        for (var index = 0; index < order.Count; index++)
        {
            if (string.Equals(order[index], name, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }

    private async Task<ModLoadOrder?> UpdateAsync(Func<ModLoadOrder, ModLoadOrder> change, CancellationToken cancellationToken)
    {
        ModLoadOrder? result = null;
        var written = await modPrefs.UpdateAsync(current => result = change(current), cancellationToken);
        return written ? result : null;
    }
}