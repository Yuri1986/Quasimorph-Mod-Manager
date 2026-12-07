namespace QMM.Core.Storage.Abstractions;

/// <summary>
/// Picks the first name in a sequence that no file or folder uses yet, for backups and timestamped folders.
/// </summary>
public interface IFreePathFinder
{
    /// <summary>
    /// Returns <paramref name="pathForAttempt" /> of 0, 1, 2, ... for the first attempt whose path is neither a file
    /// nor a folder. Attempt 0 is the preferred path; later attempts add a counter in the caller's own format.
    /// </summary>
    /// <exception cref="IOException">No attempt within the finder's limit gave a free path.</exception>
    string Find(Func<int, string> pathForAttempt);
}