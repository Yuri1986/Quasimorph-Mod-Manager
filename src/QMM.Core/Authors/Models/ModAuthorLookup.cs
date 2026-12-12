namespace QMM.Core.Authors.Models;

/// <summary>
/// What a lookup found out about who made a mod.
/// </summary>
/// <param name="Author">The author to show, or <see langword="null" /> when nobody is named.</param>
/// <param name="Status">Whether this is the answer or a fallback after Steam couldn't be read.</param>
public sealed record ModAuthorLookup(ModAuthor? Author, ModAuthorLookupStatus Status);