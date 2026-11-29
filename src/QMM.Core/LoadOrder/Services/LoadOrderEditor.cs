using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Abstractions;
using QMM.Core.LoadOrder.Models;

namespace QMM.Core.LoadOrder.Services;

/// <summary>
/// <see cref="ILoadOrderEditor" />: list edits with ordinal name comparison, as the game uses.
/// </summary>
public sealed class LoadOrderEditor : ILoadOrderEditor
{
    /// <inheritdoc />
    public ModLoadOrder SetEnabled(ModLoadOrder loadOrder, string uniqueModName, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(loadOrder);
        ArgumentNullException.ThrowIfNull(uniqueModName);

        return enabled
            ? (loadOrder with { Disabled = [.. loadOrder.Disabled.Where(name => !IsSame(name, uniqueModName))] })
            : loadOrder.Disabled.Contains(uniqueModName, StringComparer.Ordinal)
            ? loadOrder
            : loadOrder with { Disabled = [.. loadOrder.Disabled, uniqueModName] };
    }

    /// <inheritdoc />
    public ModLoadOrder Move(ModLoadOrder loadOrder, string uniqueModName, string anchor, LoadOrderPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(loadOrder);
        ArgumentNullException.ThrowIfNull(uniqueModName);
        ArgumentNullException.ThrowIfNull(anchor);

        if (IsSame(uniqueModName, anchor))
        {
            return loadOrder;
        }

        var order = loadOrder.Order.Where(name => !IsSame(name, uniqueModName)).ToList();
        var anchorIndex = order.FindIndex(name => IsSame(name, anchor));
        if (anchorIndex < 0)
        {
            order.Add(uniqueModName);
        }
        else
        {
            order.Insert(placement == LoadOrderPlacement.After ? anchorIndex + 1 : anchorIndex, uniqueModName);
        }

        return loadOrder with { Order = order };
    }

    /// <inheritdoc />
    public ModLoadOrder CleanUp(ModLoadOrder loadOrder, IReadOnlySet<string> installed)
    {
        ArgumentNullException.ThrowIfNull(loadOrder);
        ArgumentNullException.ThrowIfNull(installed);

        return new ModLoadOrder(
            [.. loadOrder.Order.Where(installed.Contains)],
            [.. loadOrder.Disabled.Where(installed.Contains)]);
    }

    private static bool IsSame(string left, string right) => string.Equals(left, right, StringComparison.Ordinal);
}