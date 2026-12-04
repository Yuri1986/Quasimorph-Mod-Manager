using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Abstractions;

namespace QMM.Core.LoadOrder.Services;

/// <summary>
/// <see cref="ILoadOrderStaging" /> as pure list edits. UniqueModNames compare ordinally, like the game.
/// </summary>
public sealed class LoadOrderStaging : ILoadOrderStaging
{
    /// <inheritdoc />
    public IReadOnlyList<string> ActiveNames(ModLoadOrder loadOrder, IReadOnlyList<string> installed)
    {
        ArgumentNullException.ThrowIfNull(loadOrder);
        ArgumentNullException.ThrowIfNull(installed);

        var installedSet = new HashSet<string>(installed, StringComparer.Ordinal);
        var disabled = new HashSet<string>(loadOrder.Disabled, StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var active = new List<string>();
        foreach (var name in loadOrder.Order.Concat(installed))
        {
            if (installedSet.Contains(name) && !disabled.Contains(name) && seen.Add(name))
            {
                active.Add(name);
            }
        }

        return active;
    }

    /// <inheritdoc />
    public ModLoadOrder Activate(ModLoadOrder loadOrder, IReadOnlyList<string> installed, IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);

        var adding = new HashSet<string>(names, StringComparer.Ordinal);
        var active = ActiveNames(loadOrder, installed).Where(name => !adding.Contains(name)).ToList();
        active.AddRange(names.Distinct(StringComparer.Ordinal));
        var enabled = loadOrder with { Disabled = [.. loadOrder.Disabled.Where(name => !adding.Contains(name))] };
        return WithActiveOrder(enabled, active);
    }

    /// <inheritdoc />
    public ModLoadOrder Deactivate(ModLoadOrder loadOrder, IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(loadOrder);
        ArgumentNullException.ThrowIfNull(names);

        var disabled = loadOrder.Disabled.ToList();
        foreach (var name in names)
        {
            if (!disabled.Contains(name, StringComparer.Ordinal))
            {
                disabled.Add(name);
            }
        }

        return loadOrder with { Disabled = disabled };
    }

    /// <inheritdoc />
    public ModLoadOrder Move(ModLoadOrder loadOrder, IReadOnlyList<string> installed, string name, int offset)
    {
        var active = ActiveNames(loadOrder, installed).ToList();
        var from = active.IndexOf(name);
        if (from < 0)
        {
            return loadOrder;
        }

        var to = Math.Clamp(from + offset, 0, active.Count - 1);
        if (to == from)
        {
            return loadOrder;
        }

        active.RemoveAt(from);
        active.Insert(to, name);
        return WithActiveOrder(loadOrder, active);
    }

    /// <inheritdoc />
    public ModLoadOrder MoveTo(ModLoadOrder loadOrder, IReadOnlyList<string> installed, string name, string target)
    {
        var active = ActiveNames(loadOrder, installed).ToList();
        var from = active.IndexOf(name);
        var to = active.IndexOf(target);
        return from < 0 || to < 0 || from == to ? loadOrder : Move(loadOrder, installed, name, to - from);
    }

    /// <inheritdoc />
    public ModLoadOrder Reorder(ModLoadOrder loadOrder, IReadOnlyList<string> installed, IReadOnlyList<string> activeOrder)
    {
        ArgumentNullException.ThrowIfNull(activeOrder);

        var active = ActiveNames(loadOrder, installed);
        var activeSet = new HashSet<string>(active, StringComparer.Ordinal);
        var ordered = activeOrder.Where(activeSet.Contains).Distinct(StringComparer.Ordinal).ToList();
        ordered.AddRange(active.Where(name => !ordered.Contains(name, StringComparer.Ordinal)));
        return WithActiveOrder(loadOrder, ordered);
    }

    /// <inheritdoc />
    public ModLoadOrder ApplyActive(ModLoadOrder loadOrder, IReadOnlyList<string> installed, IReadOnlyList<string> activeOrder)
    {
        ArgumentNullException.ThrowIfNull(loadOrder);
        ArgumentNullException.ThrowIfNull(installed);
        ArgumentNullException.ThrowIfNull(activeOrder);

        var installedSet = new HashSet<string>(installed, StringComparer.Ordinal);
        var active = activeOrder.Where(installedSet.Contains).Distinct(StringComparer.Ordinal).ToList();
        var activeSet = new HashSet<string>(active, StringComparer.Ordinal);
        var disabled = loadOrder.Disabled.Where(name => !activeSet.Contains(name)).ToList();
        disabled.AddRange(installed.Distinct(StringComparer.Ordinal)
            .Where(name => !activeSet.Contains(name) && !disabled.Contains(name, StringComparer.Ordinal)));
        return WithActiveOrder(loadOrder with { Disabled = disabled }, active);
    }

    /// <inheritdoc />
    public ModLoadOrder Normalize(ModLoadOrder loadOrder, IReadOnlyList<string> installed) =>
        WithActiveOrder(loadOrder, ActiveNames(loadOrder, installed));

    /// <inheritdoc />
    public int CountChanges(ModLoadOrder saved, ModLoadOrder staged, IReadOnlyList<string> installed)
    {
        var before = ActiveNames(saved, installed);
        var after = ActiveNames(staged, installed);
        var beforeSet = new HashSet<string>(before, StringComparer.Ordinal);
        var afterSet = new HashSet<string>(after, StringComparer.Ordinal);
        var switched = before.Count(name => !afterSet.Contains(name)) + after.Count(name => !beforeSet.Contains(name));

        // The mods active in both lists that keep their relative order form the longest increasing run of their old
        // positions; every other one of them had to move.
        var oldIndex = before.Select((name, index) => (name, index)).ToDictionary(item => item.name, item => item.index, StringComparer.Ordinal);
        var positions = after.Where(beforeSet.Contains).Select(name => oldIndex[name]).ToList();
        return switched + positions.Count - LongestIncreasingRun(positions);
    }

    // Order = the active names, then every other entry of the current Order in its place.
    private static ModLoadOrder WithActiveOrder(ModLoadOrder loadOrder, IReadOnlyList<string> active)
    {
        var activeSet = new HashSet<string>(active, StringComparer.Ordinal);
        return loadOrder with { Order = [.. active, .. loadOrder.Order.Where(name => !activeSet.Contains(name))] };
    }

    // Patience sorting: the length of the longest strictly increasing subsequence.
    private static int LongestIncreasingRun(IReadOnlyList<int> values)
    {
        var tails = new List<int>();
        foreach (var value in values)
        {
            var index = tails.BinarySearch(value);
            index = index < 0 ? ~index : index;
            if (index == tails.Count)
            {
                tails.Add(value);
            }
            else
            {
                tails[index] = value;
            }
        }

        return tails.Count;
    }
}