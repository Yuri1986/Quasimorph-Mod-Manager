using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Abstractions;
using QMM.Core.LoadOrder.Models;

namespace QMM.Core.LoadOrder.Services;

/// <summary>
/// <see cref="ILoadOrderSorter" />: Kahn's algorithm that always places the earliest entry whose dependencies are all
/// placed, so an entry only moves when a dependency forces it. Entries that can never be placed belong to, or depend
/// on, a cycle; the cycles are found as strongly connected components (Tarjan) and reported.
/// </summary>
public sealed class LoadOrderSorter : ILoadOrderSorter
{
    /// <inheritdoc />
    public LoadOrderSortResult Sort(IReadOnlyList<string> order, IReadOnlyList<InstalledMod> mods)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(mods);

        var entries = Entries(order, mods);
        var dependencies = Dependencies(entries, mods);
        var placed = new HashSet<string>(StringComparer.Ordinal);
        var remaining = new List<string>(entries);
        var sorted = new List<string>(entries.Count);
        while (remaining.Count > 0)
        {
            var next = remaining.FindIndex(name => dependencies[name].All(placed.Contains));
            if (next < 0)
            {
                return new LoadOrderSortResult(order, FindCycles(remaining, dependencies));
            }

            placed.Add(remaining[next]);
            sorted.Add(remaining[next]);
            remaining.RemoveAt(next);
        }

        return new LoadOrderSortResult(sorted, []);
    }

    // The current order without repeated names, then the installed mods it misses.
    private static List<string> Entries(IReadOnlyList<string> order, IReadOnlyList<InstalledMod> mods)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var entries = new List<string>(order.Count);
        foreach (var name in order.Concat(mods.Select(mod => mod.UniqueModName).OfType<string>()))
        {
            if (seen.Add(name))
            {
                entries.Add(name);
            }
        }

        return entries;
    }

    // Each entry's dependencies among the entries; copies of a mod (duplicates) contribute all of theirs.
    private static Dictionary<string, List<string>> Dependencies(List<string> entries, IReadOnlyList<InstalledMod> mods)
    {
        var present = new HashSet<string>(entries, StringComparer.Ordinal);
        var dependencies = entries.ToDictionary(name => name, _ => new List<string>(), StringComparer.Ordinal);
        foreach (var mod in mods)
        {
            if (mod.UniqueModName is not { } name || mod.Manifest.Manifest is not { } manifest)
            {
                continue;
            }

            foreach (var dependency in manifest.Dependencies)
            {
                if (present.Contains(dependency) && !dependencies[name].Contains(dependency, StringComparer.Ordinal))
                {
                    dependencies[name].Add(dependency);
                }
            }
        }

        return dependencies;
    }

    private static List<DependencyCycle> FindCycles(List<string> remaining, Dictionary<string, List<string>> dependencies)
    {
        var position = remaining.Select((name, index) => (name, index)).ToDictionary(item => item.name, item => item.index, StringComparer.Ordinal);
        var cycles = new List<DependencyCycle>();
        foreach (var component in new Tarjan(remaining, dependencies).Components())
        {
            var members = new HashSet<string>(component, StringComparer.Ordinal);
            var first = component.OrderBy(name => position[name]).First();
            if (component.Count > 1 || dependencies[first].Contains(first, StringComparer.Ordinal))
            {
                cycles.Add(new DependencyCycle(PathBack(first, members, dependencies, position)));
            }
        }

        return [.. cycles.OrderBy(cycle => position[cycle.Names[0]])];
    }

    // A shortest path from first through its dependencies back to first, inside one component.
    private static List<string> PathBack(
        string first,
        HashSet<string> members,
        Dictionary<string, List<string>> dependencies,
        Dictionary<string, int> position)
    {
        var previous = new Dictionary<string, string>(StringComparer.Ordinal);
        var queue = new Queue<string>([first]);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var dependency in dependencies[current].Where(members.Contains).OrderBy(name => position[name]))
            {
                if (dependency == first)
                {
                    var path = new List<string> { current };
                    while (path[^1] != first)
                    {
                        path.Add(previous[path[^1]]);
                    }

                    path.Reverse();
                    return path;
                }

                if (previous.TryAdd(dependency, current))
                {
                    queue.Enqueue(dependency);
                }
            }
        }

        return [first];
    }

    // Tarjan's strongly connected components over the entries left when the sort got stuck.
    private sealed class Tarjan
    {
        private readonly List<string> _nodeList;
        private readonly Dictionary<string, List<string>> _edges;
        private readonly Dictionary<string, int> _index = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _lowLink = new(StringComparer.Ordinal);
        private readonly HashSet<string> _onStack = new(StringComparer.Ordinal);
        private readonly Stack<string> _stack = new();
        private readonly HashSet<string> _nodes;
        private readonly List<List<string>> _components = [];
        private int _next;

        public Tarjan(List<string> nodes, Dictionary<string, List<string>> edges)
        {
            ArgumentNullException.ThrowIfNull(nodes);
            ArgumentNullException.ThrowIfNull(edges);
            _nodeList = nodes;
            _edges = edges;
            _nodes = new(nodes, StringComparer.Ordinal);
        }

        public List<List<string>> Components()
        {
            foreach (var node in _nodeList.Where(node => !_index.ContainsKey(node)))
            {
                Visit(node);
            }

            return _components;
        }

        private void Visit(string node)
        {
            _index[node] = _lowLink[node] = _next++;
            _stack.Push(node);
            _onStack.Add(node);
            foreach (var target in _edges[node].Where(_nodes.Contains))
            {
                if (!_index.TryGetValue(target, out int value))
                {
                    Visit(target);
                    _lowLink[node] = Math.Min(_lowLink[node], _lowLink[target]);
                }
                else if (_onStack.Contains(target))
                {
                    _lowLink[node] = Math.Min(_lowLink[node], value);
                }
            }

            if (_lowLink[node] != _index[node])
            {
                return;
            }

            var component = new List<string>();
            string member;
            do
            {
                member = _stack.Pop();
                _onStack.Remove(member);
                component.Add(member);
            }
            while (member != node);
            _components.Add(component);
        }
    }
}