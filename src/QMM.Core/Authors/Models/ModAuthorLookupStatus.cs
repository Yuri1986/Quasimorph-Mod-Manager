namespace QMM.Core.Authors.Models;

/// <summary>
/// Whether a <see cref="ModAuthorLookup" /> is the answer, or only what was known when Steam couldn't be read.
/// </summary>
public enum ModAuthorLookupStatus
{
    /// <summary>
    /// The answer: asking again this run gives the same (an author, or nobody named).
    /// </summary>
    Answered,

    /// <summary>
    /// Steam couldn't be read in full (no answer, or the profile without its name): the author is what is known
    /// meanwhile, and asking again later may give more.
    /// </summary>
    Failed,
}