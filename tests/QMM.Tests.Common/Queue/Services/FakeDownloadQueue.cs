using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.Tests.Common.Queue.Services;

/// <summary>
/// An in-memory <see cref="IDownloadQueue" /> with the real queue's rules (duplicates by key are reported, not added).
/// </summary>
public sealed class FakeDownloadQueue : IDownloadQueue
{
    private List<QueueEntry> _entries = [];

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<QueueEntry> Entries => _entries;

    /// <inheritdoc />
    public string? Problem { get; set; }

    /// <summary>
    /// How many times <see cref="LoadAsync" /> ran.
    /// </summary>
    public int LoadCalls { get; private set; }

    /// <summary>
    /// Replaces the entries without raising <see cref="Changed" />, as if they were read from <c>queue.json</c>.
    /// </summary>
    public FakeDownloadQueue With(params QueueEntry[] entries)
    {
        _entries = [.. entries];
        return this;
    }

    /// <inheritdoc />
    public Task LoadAsync(CancellationToken cancellationToken = default)
    {
        LoadCalls++;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<QueueAddResult> AddAsync(IEnumerable<QueueEntry> entries, CancellationToken cancellationToken = default)
    {
        var added = new List<QueueEntry>();
        var duplicates = new List<QueueEntry>();
        foreach (var entry in entries)
        {
            (_entries.Any(existing => existing.Key == entry.Key) || added.Any(other => other.Key == entry.Key)
                ? duplicates
                : added).Add(entry);
        }

        return Change(() => _entries.AddRange(added), new QueueAddResult(added, duplicates));
    }

    /// <inheritdoc />
    public Task RemoveAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default)
    {
        var removed = keys.ToHashSet(StringComparer.Ordinal);
        return Change(() => _entries.RemoveAll(entry => removed.Contains(entry.Key)), true);
    }

    /// <inheritdoc />
    public Task ClearAsync(CancellationToken cancellationToken = default) => Change(_entries.Clear, true);

    /// <inheritdoc />
    public Task MarkFailedAsync(string key, string error, CancellationToken cancellationToken = default) =>
        Change(() => _entries = [.. _entries.Select(entry => entry.Key == key ? entry with { Error = error } : entry)], true);

    /// <inheritdoc />
    public Task MarkQueuedAsync(string key, CancellationToken cancellationToken = default) =>
        Change(() => _entries = [.. _entries.Select(entry => entry.Key == key ? entry with { Error = null } : entry)], true);

    private Task<T> Change<T>(Action change, T result)
    {
        change();
        Changed?.Invoke(this, EventArgs.Empty);
        return Task.FromResult(result);
    }
}