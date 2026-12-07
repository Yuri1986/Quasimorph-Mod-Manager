namespace QMM.Core.Archives.Models;

/// <summary>
/// The archive formats QMM extracts, by file extension. The one list the extractor, the GitHub asset selector and the
/// messages that name the formats are built from.
/// </summary>
public static class ArchiveFormats
{
    /// <summary>
    /// The extensions <see cref="Abstractions.IArchiveExtractor" /> reads, compared case-insensitively.
    /// </summary>
    public static readonly IReadOnlyList<string> Extensions = [".zip", ".tar.gz", ".tgz"];

    /// <summary>
    /// <see cref="Extensions" /> for messages: ".zip, .tar.gz or .tgz".
    /// </summary>
    public static readonly string ExtensionsText = string.Join(", ", Extensions.Take(Extensions.Count - 1)) + " or " + Extensions[^1];
}