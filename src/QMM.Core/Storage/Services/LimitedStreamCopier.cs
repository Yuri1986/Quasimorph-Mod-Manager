using System.IO.Abstractions;

using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Models;

namespace QMM.Core.Storage.Services;

/// <summary>
/// <see cref="ILimitedStreamCopier" /> on <see cref="IFileSystem" />.
/// </summary>
public sealed class LimitedStreamCopier : ILimitedStreamCopier
{
    private const int BufferSize = 81920;

    private readonly IFileSystem _fileSystem;

    public LimitedStreamCopier(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public async Task CopyAsync(
        Stream input,
        Stream output,
        ByteBudget budget,
        Action<long>? onProgress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(budget);

        var buffer = new byte[BufferSize];
        long copied = 0;
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            budget.Spend(read);
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            copied += read;
            onProgress?.Invoke(copied);
        }
    }

    /// <inheritdoc />
    public async Task CopyToFileAsync(
        Stream input,
        string filePath,
        ByteBudget budget,
        Action<long>? onProgress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(budget);

        var output = _fileSystem.File.Create(filePath);
        await using (output.ConfigureAwait(false))
        {
            await CopyAsync(input, output, budget, onProgress, cancellationToken).ConfigureAwait(false);
        }
    }
}