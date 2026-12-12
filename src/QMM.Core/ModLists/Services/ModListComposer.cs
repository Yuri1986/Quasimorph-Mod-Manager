using System.Globalization;

using QMM.Core.Library.Models;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.Core.ModLists.Services;

/// <summary>
/// <see cref="IModListComposer" />. UniqueModNames compare ordinally, like the game; list names by <see cref="ModList.NameComparer" />.
/// </summary>
public sealed class ModListComposer : IModListComposer
{
    /// <inheritdoc />
    public ModList Compose(string name, IReadOnlyList<string> activeNames, IReadOnlyList<InstalledMod> mods)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(activeNames);
        ArgumentNullException.ThrowIfNull(mods);

        var entries = activeNames
            .Distinct(StringComparer.Ordinal)
            .Select(uniqueName => Entry(uniqueName, mods.FirstOrDefault(mod => mod.UniqueModName == uniqueName)))
            .ToList();
        return new ModList(name.Trim(), entries);
    }

    /// <inheritdoc />
    public ModList KeepMissing(ModList list, ModList previous, IReadOnlyCollection<string> missing)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(previous);
        ArgumentNullException.ThrowIfNull(missing);

        var listed = new HashSet<string>(list.Mods.Select(entry => entry.UniqueModName), StringComparer.Ordinal);
        var kept = new HashSet<string>(missing.Where(name => !listed.Contains(name)), StringComparer.Ordinal);
        var done = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Queue<ModListEntry>(list.Mods);
        var merged = new List<ModListEntry>(list.Mods.Count + kept.Count);
        foreach (var entry in previous.Mods)
        {
            var name = entry.UniqueModName;
            if (kept.Contains(name) && done.Add(name))
            {
                merged.Add(entry);
            }
            else if (listed.Contains(name) && !done.Contains(name))
            {
                // The entries of the list up to this one, in the list's order.
                while (pending.TryDequeue(out var next))
                {
                    merged.Add(next);
                    done.Add(next.UniqueModName);
                    if (next.UniqueModName == name)
                    {
                        break;
                    }
                }
            }
        }

        merged.AddRange(pending);
        return list with { Mods = merged };
    }

    /// <inheritdoc />
    public ModList Without(ModList list, IReadOnlyCollection<string> uniqueModNames)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(uniqueModNames);

        var removed = new HashSet<string>(uniqueModNames, StringComparer.Ordinal);
        return list with { Mods = [.. list.Mods.Where(entry => !removed.Contains(entry.UniqueModName))] };
    }

    /// <inheritdoc />
    public IReadOnlyList<ModListEntry> Missing(ModList list, IReadOnlyList<InstalledMod> mods)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(mods);

        var installed = new HashSet<string>(mods.Select(mod => mod.UniqueModName).OfType<string>(), StringComparer.Ordinal);
        return [.. list.Mods.Where(entry => !installed.Contains(entry.UniqueModName))];
    }

    /// <inheritdoc />
    public string UniqueName(string name, IReadOnlyList<ModList> existing)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(existing);

        var trimmed = name.Trim();
        var taken = new HashSet<string>(existing.Select(list => list.Name), ModList.NameComparer);
        var candidate = trimmed;
        for (var number = 2; taken.Contains(candidate); number++)
        {
            candidate = string.Create(CultureInfo.InvariantCulture, $"{trimmed} ({number})");
        }

        return candidate;
    }

    private static ModListEntry Entry(string uniqueModName, InstalledMod? mod) => mod?.Source switch
    {
        WorkshopModSource workshop => new ModListEntry(uniqueModName, Title(mod), WorkshopId: workshop.WorkshopId),
        GitHubModSource gitHub => new ModListEntry(uniqueModName, Title(mod), GitHubRepository: gitHub.FullName),
        _ => new ModListEntry(uniqueModName, mod is null ? null : Title(mod)),
    };

    private static string Title(InstalledMod mod) =>
        string.IsNullOrWhiteSpace(mod.State?.Title) ? mod.Folder : mod.State.Title;
}