using System.Globalization;

using QMM.Core.Library.Models;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.Core.ModLists.Services;

/// <summary>
/// <see cref="IModListComposer" />. UniqueModNames compare ordinally, like the game; list names ignore case.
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
        var taken = new HashSet<string>(existing.Select(list => list.Name), StringComparer.OrdinalIgnoreCase);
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
        GitHubModSource gitHub => new ModListEntry(uniqueModName, Title(mod), GitHubRepository: $"{gitHub.Owner}/{gitHub.Repo}"),
        _ => new ModListEntry(uniqueModName, mod is null ? null : Title(mod)),
    };

    private static string Title(InstalledMod mod) =>
        string.IsNullOrWhiteSpace(mod.State?.Title) ? mod.Folder : mod.State.Title;
}