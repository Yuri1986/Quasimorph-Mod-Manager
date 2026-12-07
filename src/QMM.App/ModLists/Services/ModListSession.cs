using QMM.App.ModLists.Abstractions;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.Services;

/// <summary>
/// <see cref="IModListSession" /> over <see cref="IModListStore" />. Holds the lists in memory, so it is a singleton.
/// Used from the UI thread only. Writes to the file run one at a time, in the order they were made, so a write that
/// nobody awaited can't overlap the next one; it is disposable for that lock. When the file was written by a newer QMM
/// or couldn't be read, changes apply for this run but are never written, so the file isn't overwritten.
/// </summary>
public sealed class ModListSession : IModListSession, IDisposable
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private ModListsDocument _document = ModListsDocument.Empty;
    private bool _loaded;
    private bool _readOnly;

    private readonly IModListStore _store;

    public ModListSession(IModListStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = store;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<ModList> Lists => _document.Lists;

    /// <inheritdoc />
    public string? Current => _document.Current;

    /// <inheritdoc />
    public string? Problem { get; private set; }

    /// <inheritdoc />
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (_loaded)
        {
            return;
        }

        var result = await _store.LoadAsync(cancellationToken);
        _document = result.Document;
        Problem = result.Problem;
        _readOnly = result.Status is ModListsLoadStatus.TooNew or ModListsLoadStatus.Unreadable;
        _loaded = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public ModList? Find(string name) =>
        _document.Lists.FirstOrDefault(list => string.Equals(list.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <inheritdoc />
    public async Task PutAsync(ModList list, bool makeCurrent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);

        // A change before the lists were read would otherwise save over the file with only this list.
        await LoadAsync(cancellationToken);
        var lists = _document.Lists.ToList();
        var index = lists.FindIndex(item => string.Equals(item.Name, list.Name, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            lists.Add(list);
        }
        else
        {
            lists[index] = list;
        }

        await SaveAsync(new ModListsDocument(makeCurrent ? list.Name : _document.Current, lists), cancellationToken);
    }

    /// <inheritdoc />
    public Task SetCurrentAsync(string name, CancellationToken cancellationToken = default)
    {
        var list = Find(name) ?? throw new ArgumentException($"There is no mod list named {name}.", nameof(name));
        return SaveAsync(_document with { Current = list.Name }, cancellationToken);
    }

    // The new lists apply even when the file can't be written; the caller reports the error. A file that couldn't be
    // read is left alone (Problem says so).
    private async Task SaveAsync(ModListsDocument document, CancellationToken cancellationToken)
    {
        _document = document;
        Changed?.Invoke(this, EventArgs.Empty);
        if (_readOnly)
        {
            return;
        }

        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            await _store.SaveAsync(document, cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _writeLock.Dispose();
}