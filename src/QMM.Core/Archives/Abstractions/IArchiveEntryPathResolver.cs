using QMM.Core.Archives.Exceptions;

namespace QMM.Core.Archives.Abstractions;

/// <summary>
/// Turns an archive entry's name into the path it is extracted to, refusing names that could escape the destination
/// (zip-slip).
/// </summary>
public interface IArchiveEntryPathResolver
{
    /// <summary>
    /// Returns the full path of <paramref name="entryName" /> under <paramref name="destinationFolder" />. Both
    /// <c>/</c> and <c>\</c> count as separators.
    /// </summary>
    /// <exception cref="ArchiveExtractionException">The name is empty, absolute (a leading separator or a drive),
    /// contains <c>:</c> (a Windows drive or alternate data stream) or a NUL, or resolves outside the
    /// destination.</exception>
    string Resolve(string destinationFolder, string entryName);

    /// <summary>
    /// Whether <paramref name="name" />, written as one segment of an entry name, is extracted by
    /// <see cref="Resolve" /> under that same name: it isn't empty, <c>.</c> or <c>..</c>, and contains no separator
    /// (<c>/</c> or <c>\</c>), no <c>:</c> and no NUL.
    /// </summary>
    bool IsExtractedAsItself(string name);
}