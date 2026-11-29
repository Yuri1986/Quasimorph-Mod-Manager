using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Library;

/// <summary>
/// Compares <see cref="ModProblem" /> values by content (records compare their folder lists by reference).
/// </summary>
public sealed class ProblemComparer : IEqualityComparer<ModProblem>
{
    public bool Equals(ModProblem? x, ModProblem? y) =>
        x is not null && y is not null
        && x.Kind == y.Kind
        && x.Folders.SequenceEqual(y.Folders)
        && x.UniqueModName == y.UniqueModName
        && x.Dependency == y.Dependency
        && x.Detail == y.Detail;

    public int GetHashCode(ModProblem obj) => HashCode.Combine(obj.Kind, obj.UniqueModName, obj.Dependency);
}