using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModProblemDetector" />: pure checks over the scanned mods and the game's load order.
/// </summary>
public sealed class ModProblemDetector : IModProblemDetector
{
    /// <inheritdoc />
    public IReadOnlyList<ModProblem> Detect(IReadOnlyList<InstalledMod> mods, ModLoadOrder? loadOrder)
    {
        ArgumentNullException.ThrowIfNull(mods);

        var problems = new List<ModProblem>();
        AddManifestProblems(mods, problems);
        AddDuplicates(mods, problems);
        AddDependencyProblems(mods, loadOrder, problems);
        return problems;
    }

    private static void AddManifestProblems(IReadOnlyList<InstalledMod> mods, List<ModProblem> problems)
    {
        foreach (var mod in mods)
        {
            switch (mod.Manifest.Status)
            {
                case ManifestStatus.Missing:
                    problems.Add(new ModProblem(ModProblemKind.MissingManifest, [mod.Folder]));
                    break;
                case ManifestStatus.Invalid:
                    problems.Add(new ModProblem(ModProblemKind.InvalidManifest, [mod.Folder], Detail: mod.Manifest.Error));
                    break;
                case ManifestStatus.Valid:
                default:
                    break;
            }
        }
    }

    private static void AddDuplicates(IReadOnlyList<InstalledMod> mods, List<ModProblem> problems)
    {
        var duplicates = mods
            .Where(mod => mod.UniqueModName is not null)
            .GroupBy(mod => mod.UniqueModName!, StringComparer.Ordinal)
            .Where(group => group.Count() > 1);

        foreach (var group in duplicates)
        {
            problems.Add(new ModProblem(
                ModProblemKind.DuplicateUniqueModName,
                [.. group.Select(mod => mod.Folder)],
                group.Key));
        }
    }

    private static void AddDependencyProblems(
        IReadOnlyList<InstalledMod> mods,
        ModLoadOrder? loadOrder,
        List<ModProblem> problems)
    {
        var disabled = new HashSet<string>(loadOrder?.Disabled ?? [], StringComparer.Ordinal);
        var enabled = mods
            .Where(mod => mod.UniqueModName is not null && !disabled.Contains(mod.UniqueModName))
            .ToList();
        var provided = new HashSet<string>(enabled.Select(mod => mod.UniqueModName!), StringComparer.Ordinal);
        var positions = new Dictionary<string, int>(StringComparer.Ordinal);
        if (loadOrder is not null)
        {
            for (var index = 0; index < loadOrder.Order.Count; index++)
            {
                positions.TryAdd(loadOrder.Order[index], index);
            }
        }

        foreach (var mod in enabled)
        {
            var name = mod.UniqueModName!;
            foreach (var dependency in mod.Manifest.Manifest!.Dependencies.Distinct(StringComparer.Ordinal))
            {
                if (!provided.Contains(dependency))
                {
                    problems.Add(new ModProblem(ModProblemKind.MissingDependency, [mod.Folder], name, dependency));
                }
                else if (positions.TryGetValue(name, out var position)
                    && positions.TryGetValue(dependency, out var dependencyPosition)
                    && position < dependencyPosition)
                {
                    problems.Add(new ModProblem(ModProblemKind.LoadsBeforeDependency, [mod.Folder], name, dependency));
                }
            }
        }
    }
}