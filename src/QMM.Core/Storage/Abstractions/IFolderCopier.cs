using QMM.Core.Storage.Models;

namespace QMM.Core.Storage.Abstractions;

/// <summary>
/// Copies a folder with everything in it to a new place.
/// </summary>
public interface IFolderCopier
{
    /// <summary>
    /// Copies <paramref name="source" /> to <paramref name="destination" /> (created when missing), files before
    /// subfolders, each in ordinal name order. The copy runs on the thread pool, off the caller's (UI) thread.
    /// <paramref name="options" /> can skip links and cap what the copy may write; without them every entry is copied,
    /// following links. A cancelled or failed copy leaves what it has copied so far: the caller removes it.
    /// </summary>
    Task CopyAsync(
        string source,
        string destination,
        FolderCopyOptions? options = null,
        CancellationToken cancellationToken = default);
}