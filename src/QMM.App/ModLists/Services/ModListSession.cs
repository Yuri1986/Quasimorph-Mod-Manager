using Microsoft.Extensions.Logging;

using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.Models;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.Services;

/// <summary>
/// <see cref="IModListSession" /> over <see cref="IModListStore" />. Holds the lists in memory, so it is a singleton.
/// Used from the UI thread only. Writes to the file run one at a time, in the order they were made, so a write that
/// nobody awaited can't overlap the next one; it is disposable for that lock. When the file was written by a newer QMM
/// or couldn't be read, changes apply for this run but are never written, so the file isn't overwritten. The file is
/// read by one load at a time: a change made while the first read runs waits for that read instead of starting another.
/// "Default" always exists once the file was read: when the file has none (a clean install, or lists saved before QMM
/// created it), an empty "Default" is added at the read, made current when no list is, and saved.
/// </summary>
public sealed class ModListSession : IModListSession, IDisposable
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private ModListsDocument _document = ModListsDocument.Empty;
    private Task? _loadTask;
    private bool _loaded;
    private bool _readOnly;
    private bool _skippedWriteLogged;

    private readonly IModListStore _store;
    private readonly ILogger<ModListSession> _logger;

    public ModListSession(IModListStore store, ILogger<ModListSession> logger)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(logger);
        _store = store;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<ModList> Lists => _document.Lists;

    /// <inheritdoc />
    public string? Current => _document.Current;

    /// <inheritdoc />
    public string CurrentName => Current ?? ModListNames.Default;

    /// <inheritdoc />
    public ModList? CurrentList => Current is { } current ? Find(current) : null;

    /// <inheritdoc />
    public string? Problem { get; private set; }

    /// <inheritdoc />
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (_loaded)
        {
            return;
        }

        // Every caller awaits the same read; a read that failed is started again by the next call, also when nobody
        // was waiting for it any more. The read runs without any caller's token, so one caller that stops waiting
        // doesn't cancel the read the others wait for.
        if (_loadTask is { IsCompleted: true, IsCompletedSuccessfully: false })
        {
            _loadTask = null;
        }

        var load = _loadTask ??= LoadCoreAsync(CancellationToken.None);
        try
        {
            await load.WaitAsync(cancellationToken);
        }
        catch when (load.IsFaulted || load.IsCanceled)
        {
            if (ReferenceEquals(_loadTask, load))
            {
                _loadTask = null;
            }

            throw;
        }
    }

    private async Task LoadCoreAsync(CancellationToken cancellationToken)
    {
        var result = await _store.LoadAsync(cancellationToken);
        var withDefault = WithDefault(result.Document);
        _document = withDefault ?? result.Document;
        Problem = result.Problem;
        _readOnly = result.Status is ModListsLoadStatus.TooNew or ModListsLoadStatus.Unreadable;
        _loaded = true;
        Changed?.Invoke(this, EventArgs.Empty);
        if (withDefault is not null && !_readOnly)
        {
            await SaveDefaultAsync(cancellationToken);
        }
    }

    // The created "Default" stays for this run when it can't be written; the next change writes it with the others.
    private async Task SaveDefaultAsync(CancellationToken cancellationToken)
    {
        try
        {
            await WriteAsync(_document, cancellationToken);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Created the empty mod list {ModList}", ModListNames.Default);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "Couldn't save the new mod list {ModList}; the next change saves it", ModListNames.Default);
        }
    }

    // document with an empty "Default" added when it has none, and "Default" current when no stored list is; null when
    // nothing is missing.
    private ModListsDocument? WithDefault(ModListsDocument document)
    {
        var fallback = document.Lists.FirstOrDefault(list => IsProtected(list.Name));
        var hasCurrent = document.Lists.Any(list => list.IsNamed(document.Current));
        if (fallback is not null && hasCurrent)
        {
            return null;
        }

        fallback ??= new ModList(ModListNames.Default, []);
        IReadOnlyList<ModList> lists = document.Lists.Contains(fallback) ? document.Lists : [.. document.Lists, fallback];
        return new ModListsDocument(hasCurrent ? document.Current : fallback.Name, lists);
    }

    /// <inheritdoc />
    public ModList? Find(string name) =>
        _document.Lists.FirstOrDefault(list => list.IsNamed(name));

    /// <inheritdoc />
    public async Task PutAsync(ModList list, CancellationToken cancellationToken = default)
    {
        var lists = await ListsWithAsync(list, cancellationToken);
        await SaveAsync(new ModListsDocument(_document.Current, lists), cancellationToken);
    }

    /// <inheritdoc />
    public async Task PutAsCurrentAsync(ModList list, CancellationToken cancellationToken = default)
    {
        var lists = await ListsWithAsync(list, cancellationToken);
        await SaveAsync(new ModListsDocument(list.Name, lists), cancellationToken);
    }

    // The lists with list added, or in place of the list with its name.
    private async Task<List<ModList>> ListsWithAsync(ModList list, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(list);

        // A change before the lists were read would otherwise save over the file with only this list.
        await LoadAsync(cancellationToken);
        var lists = _document.Lists.ToList();
        var index = lists.FindIndex(item => item.IsNamed(list.Name));
        if (index < 0)
        {
            lists.Add(list);
        }
        else
        {
            lists[index] = list;
        }

        return lists;
    }

    /// <inheritdoc />
    public Task SetCurrentAsync(string name, CancellationToken cancellationToken = default)
    {
        var list = Find(name) ?? throw new ArgumentException($"There is no mod list named {name}.", nameof(name));
        return SaveAsync(_document with { Current = list.Name }, cancellationToken);
    }

    /// <inheritdoc />
    public bool IsProtected(string name) => ModList.NameComparer.Equals(name, ModListNames.Default);

    /// <inheritdoc />
    public async Task RenameAsync(string name, string newName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newName);

        await LoadAsync(cancellationToken);
        var list = Changeable(name);
        var trimmed = newName.Trim();
        if (_document.Lists.Any(item => !ReferenceEquals(item, list) && item.IsNamed(trimmed)))
        {
            throw new ArgumentException($"A mod list named {trimmed} already exists.", nameof(newName));
        }

        var lists = _document.Lists.Select(item => ReferenceEquals(item, list) ? item with { Name = trimmed } : item).ToList();
        var current = IsCurrent(list) ? trimmed : _document.Current;
        await SaveAsync(new ModListsDocument(current, lists), cancellationToken);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string name, CancellationToken cancellationToken = default)
    {
        await LoadAsync(cancellationToken);
        var list = Changeable(name);
        var lists = _document.Lists.Where(item => !ReferenceEquals(item, list)).ToList();
        // The read added "Default" if it was missing, and it can't be renamed or deleted, so it is always there.
        var current = IsCurrent(list) ? lists.First(item => IsProtected(item.Name)).Name : _document.Current;
        await SaveAsync(new ModListsDocument(current, lists), cancellationToken);
    }

    // The list named name, when it exists and may be renamed or deleted.
    private ModList Changeable(string name)
    {
        var list = Find(name) ?? throw new ArgumentException($"There is no mod list named {name}.", nameof(name));
        return IsProtected(list.Name)
            ? throw new ArgumentException($"The mod list {list.Name} can't be renamed or deleted.", nameof(name))
            : list;
    }

    private bool IsCurrent(ModList list) => list.IsNamed(_document.Current);

    // The new lists apply even when the file can't be written; the caller reports the error. A file that couldn't be
    // read is left alone (Problem says so).
    private async Task SaveAsync(ModListsDocument document, CancellationToken cancellationToken)
    {
        _document = document;
        Changed?.Invoke(this, EventArgs.Empty);
        if (_readOnly)
        {
            if (!_skippedWriteLogged && _logger.IsEnabled(LogLevel.Information))
            {
                _skippedWriteLogged = true;
                _logger.LogInformation("The mod lists aren't saved this run, because modlists.json couldn't be used: {Problem}", Problem);
            }

            return;
        }

        await WriteAsync(document, cancellationToken);
    }

    private async Task WriteAsync(ModListsDocument document, CancellationToken cancellationToken)
    {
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