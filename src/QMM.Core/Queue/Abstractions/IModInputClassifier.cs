using QMM.Core.Queue.Models;

namespace QMM.Core.Queue.Abstractions;

/// <summary>
/// Classifies what the user typed into the Add by ID/URL box (spec "Adding mods", by ID or URL).
/// </summary>
public interface IModInputClassifier
{
    /// <summary>
    /// Splits <paramref name="text" /> on newlines and commas and classifies each non-empty part: a Workshop ID or
    /// Workshop item URL, a GitHub repository URL (<c>https://github.com/&lt;owner&gt;/&lt;repo&gt;</c>,
    /// <c>.../releases</c>, <c>.../releases/tag/&lt;tag&gt;</c>), or a rejection with its reason.
    /// </summary>
    /// <returns>One result per part, in the order typed.</returns>
    IReadOnlyList<ClassifiedInput> Classify(string text);
}