namespace QMM.Core.Storage.Models;

/// <summary>
/// The bytes one operation (an extraction, a folder copy, a download) may still write, counted across all the files
/// it writes. Not thread-safe: one operation spends it.
/// </summary>
public sealed class ByteBudget
{
    private readonly long _maxBytes;
    private readonly Func<Exception> _createExceededException;

    /// <param name="maxBytes">The most bytes that may be spent.</param>
    /// <param name="createExceededException">
    /// Creates the exception thrown when a spend goes over <paramref name="maxBytes" />, with the caller's message.
    /// </param>
    public ByteBudget(long maxBytes, Func<Exception> createExceededException)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxBytes);
        ArgumentNullException.ThrowIfNull(createExceededException);
        _maxBytes = maxBytes;
        _createExceededException = createExceededException;
    }

    /// <summary>
    /// The bytes spent so far.
    /// </summary>
    public long Spent { get; private set; }

    /// <summary>
    /// Counts <paramref name="bytes" />, and throws the caller's exception once more than the cap has been spent.
    /// </summary>
    public void Spend(long bytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bytes);
        Spent += bytes;
        if (Spent > _maxBytes)
        {
            throw _createExceededException();
        }
    }
}