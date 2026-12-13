using Microsoft.Extensions.Logging;

using QMM.App.Library.Abstractions;
using QMM.App.ModLists.Abstractions;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.Services;

/// <summary>
/// <see cref="ICurrentListSync" /> over the library's <see cref="ILibraryState.LoadOrderSaved" /> and the mod-list
/// session. Use it on the UI thread.
/// </summary>
public sealed class CurrentListSync : ICurrentListSync, IDisposable
{
    private readonly IModListSession _session;
    private readonly IModListComposer _composer;
    private readonly ICurrentListTracker _tracker;
    private readonly ILibraryState _library;
    private readonly ILibraryCommands _libraryCommands;
    private readonly IModListSaveReporter _saves;
    private readonly ILogger<CurrentListSync> _logger;

    // The list "Save as" has just written, while it saves the load order (see OnLoadOrderSaved).
    private ModList? _savingAs;

    // The list being applied after it was loaded, while it saves the load order: it already holds what is written, and
    // also the mods that aren't installed, which composing it from the load order would drop (see OnLoadOrderSaved).
    private ModList? _applying;

    public CurrentListSync(
        IModListSession session,
        IModListComposer composer,
        ICurrentListTracker tracker,
        ILibraryState library,
        ILibraryCommands libraryCommands,
        IModListSaveReporter saves,
        ILogger<CurrentListSync> logger)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(libraryCommands);
        ArgumentNullException.ThrowIfNull(saves);
        ArgumentNullException.ThrowIfNull(logger);
        _session = session;
        _composer = composer;
        _tracker = tracker;
        _library = library;
        _libraryCommands = libraryCommands;
        _saves = saves;
        _logger = logger;
        _library.LoadOrderSaved += OnLoadOrderSaved;
    }

    /// <inheritdoc />
    public async Task ApplyLoadedListAsync(ModList list)
    {
        _tracker.ListLoaded();
        _applying = list;
        try
        {
            await _libraryCommands.SaveChangesAsync();
        }
        finally
        {
            _applying = null;
        }
    }

    /// <inheritdoc />
    public async Task SaveForNewListAsync(ModList list)
    {
        _savingAs = list;
        try
        {
            await _libraryCommands.SaveChangesAsync();
        }
        finally
        {
            _savingAs = null;
        }
    }

    /// <inheritdoc />
    public void Dispose() => _library.LoadOrderSaved -= OnLoadOrderSaved;

    // Save wrote modprefs.json: the current list follows what was written, not edits staged while it was written (they
    // stay unsaved, and the next Save brings them to the list too). During "Save as" the list was just written with the
    // same content, so it isn't written twice. The list keeps its missing mods at their places, so they still join the
    // Active list once installed.
    // An event handler can't pass an exception on, so one that TrySaveAsync doesn't handle is logged here.
    private async void OnLoadOrderSaved(object? sender, EventArgs e)
    {
        try
        {
            if (_applying is { } applying && applying.IsNamed(_session.Current))
            {
                return;
            }

            await _saves.TrySaveAsync(() =>
            {
                var list = ComposeApplied();
                return _savingAs is { } saved && IsSameList(saved, list)
                    ? Task.CompletedTask
                    : _session.PutAsCurrentAsync(list);
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Couldn't update the current mod list after saving the load order");
        }
    }

    /// <inheritdoc />
    public bool IsCurrentListOutOfStep
    {
        get
        {
            if (!_library.IsLoadOrderKnown || _library.HasChanges)
            {
                return false;
            }

            var missing = new HashSet<string>(_tracker.MissingNames, StringComparer.Ordinal);
            var stored = _session.CurrentList?.Mods.Select(entry => entry.UniqueModName).Where(name => !missing.Contains(name)) ?? [];
            return !stored.SequenceEqual(_library.SavedActiveNames, StringComparer.Ordinal);
        }
    }

    /// <inheritdoc />
    public async Task<bool> StoreAppliedOrderAsync()
    {
        var list = ComposeApplied();
        var stored = await _saves.TrySaveAsync(() => _session.PutAsCurrentAsync(list));
        if (stored && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Stored the mods active in the game in the mod list {ModList}", list.Name);
        }

        return stored;
    }

    // The current list as the load order written to the game makes it, with the stored list's missing mods kept.
    private ModList ComposeApplied()
    {
        var list = _composer.Compose(_session.CurrentName, _library.SavedActiveNames, _library.InstalledMods);
        return _session.CurrentList is { } stored ? _composer.KeepMissing(list, stored, _tracker.MissingNames) : list;
    }

    private bool IsSameList(ModList saved, ModList list) =>
        saved.IsNamed(list.Name)
        && list.IsNamed(_session.Current)
        && saved.Mods.SequenceEqual(list.Mods);
}