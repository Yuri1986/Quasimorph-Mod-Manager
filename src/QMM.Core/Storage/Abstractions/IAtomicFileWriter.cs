namespace QMM.Core.Storage.Abstractions;

/// <summary>
/// Replaces a file so that it is either the old or the new file: the content goes to a temporary file in the same
/// folder, which is flushed to disk and then moved over the target.
/// </summary>
public interface IAtomicFileWriter
{
    /// <summary>
    /// Writes <paramref name="path" /> through <paramref name="write" />, which gets the temporary file's stream. The
    /// temporary file is named <c>&lt;path&gt;&lt;temporarySuffix&gt;&lt;random&gt;</c>. When anything fails, the
    /// temporary file is deleted if possible and the original exception is thrown; a failed delete never hides it.
    /// The folder must exist.
    /// </summary>
    Task WriteAsync(
        string path,
        string temporarySuffix,
        Func<Stream, CancellationToken, Task> write,
        CancellationToken cancellationToken = default);
}