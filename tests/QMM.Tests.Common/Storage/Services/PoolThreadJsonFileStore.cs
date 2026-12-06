using QMM.Core.Storage.Abstractions;

namespace QMM.Tests.Common.Storage.Services;

/// <summary>
/// <see cref="IJsonFileStore{T}" /> that runs every call of an inner store on the thread pool, so its tasks complete
/// there, as real file I/O does. Core's <c>ConfigureAwait(false)</c> then goes on on a pool thread, which lets UI
/// tests prove that whatever Core calls back afterwards reaches the view models on the UI thread.
/// </summary>
/// <typeparam name="T">The stored document.</typeparam>
public sealed class PoolThreadJsonFileStore<T> : IJsonFileStore<T>
    where T : class
{
    private readonly IJsonFileStore<T> _inner;

    public PoolThreadJsonFileStore(IJsonFileStore<T> inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
    }

    /// <inheritdoc />
    public int CurrentVersion => _inner.CurrentVersion;

    /// <inheritdoc />
    public Task<T?> LoadAsync(string path, CancellationToken cancellationToken = default) =>
        Task.Run(() => _inner.LoadAsync(path, cancellationToken), CancellationToken.None);

    /// <inheritdoc />
    public Task SaveAsync(string path, T value, CancellationToken cancellationToken = default) =>
        Task.Run(() => _inner.SaveAsync(path, value, cancellationToken), CancellationToken.None);
}