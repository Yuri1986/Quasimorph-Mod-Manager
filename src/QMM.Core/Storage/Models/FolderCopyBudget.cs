namespace QMM.Core.Storage.Models;

/// <summary>
/// What one folder copy may still write: the files and folders counted here, the bytes in <see cref="Bytes" />.
/// Not thread-safe: one copy spends it.
/// </summary>
public sealed class FolderCopyBudget
{
    private readonly int _maxEntries;
    private readonly Func<Exception> _createTooManyEntriesException;
    private int _entries;

    /// <param name="maxEntries">The most files and folders that may be copied.</param>
    /// <param name="createTooManyEntriesException">
    /// Creates the exception thrown when the copy counts more than <paramref name="maxEntries" /> entries.
    /// </param>
    /// <param name="bytes">The bytes the copy may write.</param>
    public FolderCopyBudget(int maxEntries, Func<Exception> createTooManyEntriesException, ByteBudget bytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxEntries);
        ArgumentNullException.ThrowIfNull(createTooManyEntriesException);
        ArgumentNullException.ThrowIfNull(bytes);
        _maxEntries = maxEntries;
        _createTooManyEntriesException = createTooManyEntriesException;
        Bytes = bytes;
    }

    /// <summary>
    /// The bytes the copy may still write.
    /// </summary>
    public ByteBudget Bytes { get; }

    /// <summary>
    /// Counts one file or folder, and throws the caller's exception once more than the cap has been counted.
    /// </summary>
    public void CountEntry()
    {
        if (++_entries > _maxEntries)
        {
            throw _createTooManyEntriesException();
        }
    }
}