using QMM.Core.Archives.Exceptions;

namespace QMM.Core.Archives.Abstractions;

/// <summary>
/// Extracts <c>.zip</c>, <c>.tar.gz</c> and <c>.tgz</c> archives safely (spec "From archive"): every entry must stay
/// inside the destination folder, links are refused, and the total size and entry count are capped
/// (<see cref="Models.ArchiveLimits" />). File modes are not restored.
/// </summary>
public interface IArchiveExtractor
{
    /// <summary>
    /// Whether <paramref name="archivePath" /> has an extension this extractor reads (<c>.zip</c>, <c>.tar.gz</c>,
    /// <c>.tgz</c>; case-insensitive).
    /// </summary>
    bool IsSupported(string archivePath);

    /// <summary>
    /// Extracts <paramref name="archivePath" /> into <paramref name="destinationFolder" />, creating it if needed.
    /// </summary>
    /// <exception cref="ArchiveExtractionException">The archive is unsupported, unreadable or unsafe, or exceeds a
    /// cap. Nothing is written outside the destination; what was extracted so far stays for the caller to delete.</exception>
    /// <exception cref="OperationCanceledException">Cancelled; the same applies.</exception>
    Task ExtractAsync(string archivePath, string destinationFolder, CancellationToken cancellationToken = default);
}