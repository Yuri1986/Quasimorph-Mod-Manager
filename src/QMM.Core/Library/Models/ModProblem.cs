namespace QMM.Core.Library.Models;

/// <summary>
/// One entry of the Problems panel.
/// </summary>
/// <param name="Kind">What is wrong.</param>
/// <param name="Folders">The folders involved: one, or every folder of a duplicate.</param>
/// <param name="UniqueModName">The mod's <c>UniqueModName</c>, when known (for a duplicate, the shared name).</param>
/// <param name="Dependency">The dependency concerned, for <see cref="ModProblemKind.MissingDependency" /> and <see cref="ModProblemKind.LoadsBeforeDependency" />.</param>
/// <param name="Detail">Why a manifest is invalid, for <see cref="ModProblemKind.InvalidManifest" />.</param>
public sealed record ModProblem(
    ModProblemKind Kind,
    IReadOnlyList<string> Folders,
    string? UniqueModName = null,
    string? Dependency = null,
    string? Detail = null);