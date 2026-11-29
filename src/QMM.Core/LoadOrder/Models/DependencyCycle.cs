namespace QMM.Core.LoadOrder.Models;

/// <summary>
/// Mods whose dependencies form a circle, so no load order can put each after its dependencies.
/// </summary>
/// <param name="Names">
/// The <c>UniqueModName</c> values along the circle: each depends on the next, and the last on the first. A mod that
/// lists itself is a circle of one.
/// </param>
public sealed record DependencyCycle(IReadOnlyList<string> Names)
{
    /// <summary>
    /// The circle as text, for example <c>A → B → A</c> (→ reads "depends on").
    /// </summary>
    public override string ToString() => string.Join(" → ", Names.Append(Names[0]));
}