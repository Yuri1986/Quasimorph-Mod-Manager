namespace QMM.Core.Library.Models;

/// <summary>
/// One problem a scan found, shown as a warning on the rows of its folders and in the details panel.
/// </summary>
/// <param name="Kind">What is wrong.</param>
/// <param name="Folders">The folders involved: one, or every folder of a duplicate.</param>
/// <param name="UniqueModName">The mod's <c>UniqueModName</c>, when known (for a duplicate, the shared name).</param>
/// <param name="Dependency">The dependency concerned, for <see cref="ModProblemKind.MissingDependency" /> and <see cref="ModProblemKind.LoadsBeforeDependency" />.</param>
/// <param name="Detail">Why a manifest is invalid, for <see cref="ModProblemKind.InvalidManifest" />, or why a mod failed to load, for <see cref="ModProblemKind.LoadFailed" />.</param>
/// <param name="LoggedAt">When <c>Player.log</c> was written (UTC), for <see cref="ModProblemKind.LoadFailed" />.</param>
public sealed record ModProblem(
    ModProblemKind Kind,
    IReadOnlyList<string> Folders,
    string? UniqueModName = null,
    string? Dependency = null,
    string? Detail = null,
    DateTimeOffset? LoggedAt = null);