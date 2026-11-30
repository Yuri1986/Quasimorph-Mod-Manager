namespace QMM.Core.Queue.Models;

/// <summary>
/// One line (or comma-separated part) of the Add by ID/URL box, classified by its pattern.
/// </summary>
/// <param name="Text">The trimmed text.</param>
/// <param name="Kind">What it is.</param>
/// <param name="WorkshopId">The Workshop ID, for <see cref="ModInputKind.Workshop" />.</param>
/// <param name="GitHub">The repository, for <see cref="ModInputKind.GitHub" />.</param>
/// <param name="Reason">Why it can't be queued; set only for <see cref="ModInputKind.Rejected" />.</param>
public sealed record ClassifiedInput(
    string Text,
    ModInputKind Kind,
    ulong? WorkshopId = null,
    GitHubRepositoryReference? GitHub = null,
    string? Reason = null);