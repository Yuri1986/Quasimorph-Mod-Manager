using QMM.Core.Library.Models;

namespace QMM.Core.Library.Abstractions;

/// <summary>
/// Parses the text of a <c>modmanifest.json</c>.
/// </summary>
public interface IModManifestParser
{
    /// <summary>
    /// Parses <paramref name="json" />. Field names match case-insensitively, unknown fields are ignored, comments and
    /// trailing commas are allowed. Never throws for bad content: returns <see cref="ManifestStatus.Invalid" /> with
    /// the reason instead.
    /// </summary>
    ManifestReadResult Parse(string json);
}