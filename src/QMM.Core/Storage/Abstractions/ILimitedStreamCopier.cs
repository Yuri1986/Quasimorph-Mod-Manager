using QMM.Core.Storage.Models;

namespace QMM.Core.Storage.Abstractions;

/// <summary>
/// Copies a stream while counting the bytes against a <see cref="ByteBudget" />, so a source that is larger than it
/// claims can't write past the cap.
/// </summary>
public interface ILimitedStreamCopier
{
    /// <summary>
    /// Copies <paramref name="input" /> to <paramref name="output" />. Each chunk is spent from
    /// <paramref name="budget" /> before it is written, so the budget's exception stops the copy before the cap is
    /// passed. <paramref name="onProgress" /> gets the bytes this call has written so far after each chunk.
    /// </summary>
    Task CopyAsync(
        Stream input,
        Stream output,
        ByteBudget budget,
        Action<long>? onProgress,
        CancellationToken cancellationToken);

    /// <summary>
    /// Creates (or overwrites) <paramref name="filePath" /> and copies <paramref name="input" /> into it like
    /// <see cref="CopyAsync" />. The folder must exist.
    /// </summary>
    Task CopyToFileAsync(
        Stream input,
        string filePath,
        ByteBudget budget,
        Action<long>? onProgress,
        CancellationToken cancellationToken);
}