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
    private int _loads;
    private int _saves;

    public PoolThreadJsonFileStore(IJsonFileStore<T> inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
    }

    /// <inheritdoc />
    public int CurrentVersion => _inner.CurrentVersion;

    /// <summary>
    /// How many loads went through this store, so a test can check that the code it covers uses it.
    /// </summary>
    public int Loads => Volatile.Read(ref _loads);

    /// <summary>
    /// How many saves went through this store.
    /// </summary>
    public int Saves => Volatile.Read(ref _saves);

    /// <inheritdoc />
    public Task<T?> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _loads);
        return Task.Run(() => _inner.LoadAsync(path, cancellationToken), CancellationToken.None);
    }

    /// <inheritdoc />
    public Task SaveAsync(string path, T value, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _saves);
        return Task.Run(() => _inner.SaveAsync(path, value, cancellationToken), CancellationToken.None);
    }

    /// <inheritdoc />
    public string CopyAside(string path) => _inner.CopyAside(path);
}