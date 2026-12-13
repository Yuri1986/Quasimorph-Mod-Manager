using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Library.Abstractions;
using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.Models;
using QMM.App.ModLists.ViewModels;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.Services;

/// <summary>
/// <see cref="IModListSwitchWorkflow" /> over the mod-list session and the library. Holds no state: the session holds
/// the lists, and <see cref="ICurrentListSync" /> the list whose load order is being written.
/// </summary>
public sealed class ModListSwitchWorkflow : IModListSwitchWorkflow
{
    private static readonly ModListNamePrompt SaveAsPrompt = new(
        "Save mod list",
        "Save current mods as a new list",
        "The list holds the Active list in load order. Apply to game writes it to the game and to this list from now on.",
        "Save list");

    private static readonly ModListNamePrompt NewPrompt = new(
        "New mod list",
        "New empty mod list",
        "The new list starts with no active mods: every installed mod moves to Inactive, and the game gets it at once.",
        "Create list");

    private readonly IModListSession _session;
    private readonly IModListComposer _composer;
    private readonly IModListFileTransfer _transfer;
    private readonly IMissingModsOffer _missingOffer;
    private readonly ICurrentListSync _sync;
    private readonly ILibraryState _library;
    private readonly ILibraryCommands _libraryCommands;
    private readonly IDialogService _dialogs;
    private readonly IModListSaveReporter _saves;
    private readonly ILogger<ModListSwitchWorkflow> _logger;

    // Appended to a list's name by Copy (then " (2)", " (3)", ... while that name is taken).
    private const string CopySuffix = "_Copy";

    public ModListSwitchWorkflow(
        IModListSession session,
        IModListComposer composer,
        IModListFileTransfer transfer,
        IMissingModsOffer missingOffer,
        ICurrentListSync sync,
        ILibraryState library,
        ILibraryCommands libraryCommands,
        IDialogService dialogs,
        IModListSaveReporter saves,
        ILogger<ModListSwitchWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(transfer);
        ArgumentNullException.ThrowIfNull(missingOffer);
        ArgumentNullException.ThrowIfNull(sync);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(libraryCommands);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(saves);
        ArgumentNullException.ThrowIfNull(logger);
        _session = session;
        _composer = composer;
        _transfer = transfer;
        _missingOffer = missingOffer;
        _sync = sync;
        _library = library;
        _libraryCommands = libraryCommands;
        _dialogs = dialogs;
        _saves = saves;
        _logger = logger;
    }

    /// <inheritdoc />
    public string CurrentName => _session.CurrentName;

    /// <inheritdoc />
    public bool HasCurrentList => _session.CurrentList is not null;

    /// <inheritdoc />
    public bool CanChangeCurrentList => ChangeableList is not null;

    // The current list when it may be renamed or deleted.
    private ModList? ChangeableList => _session.CurrentList is { } list && !_session.IsProtected(list.Name) ? list : null;

    /// <inheritdoc />
    public async Task LoadAsync(string name)
    {
        if (_session.Find(name) is not { } list || !await ResolveChangesAsync(list.Name))
        {
            return;
        }

        await LoadListAsync(list);
    }

    private ModList Compose(string name) => _composer.Compose(name, _library.ActiveNames, _library.InstalledMods);

    // Makes list the Active list and the current list, applies it to the game and offers its missing mods (queued, or
    // removed from the list, as the user chooses). When the load order can't be staged nothing changes; when applying is
    // refused (the guard) or fails, the list stays current and staged, so Apply to game can write it later.
    private async Task LoadListAsync(ModList list)
    {
        if (!await StageAsync(list))
        {
            return;
        }

        await _saves.TrySaveAsync(() => _session.SetCurrentAsync(list.Name));
        await _sync.ApplyLoadedListAsync(list);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Loaded the mod list {ModList}", list.Name);
        }

        var answer = await _missingOffer.OfferAsync(list, _library.InstalledMods);
        if (answer.Choice == MissingModsChoice.RemoveFromList)
        {
            await RemoveMissingAsync(list.Name, answer.Missing);
        }
    }

    // "Remove from list" in the missing-mods offer: the entries it showed leave the stored list, the others keep their
    // order. The tracker follows the session, so they are no longer missing mods that later saves keep.
    private async Task RemoveMissingAsync(string name, IReadOnlyList<ModListEntry> missing)
    {
        if (_session.Find(name) is not { } stored)
        {
            return;
        }

        var trimmed = _composer.Without(stored, [.. missing.Select(entry => entry.UniqueModName)]);
        var count = stored.Mods.Count - trimmed.Mods.Count;
        if (count == 0)
        {
            return;
        }

        await _saves.TrySaveAsync(() => _session.PutAsync(trimmed));
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Removed {Count} missing mods from the mod list {ModList}", count, stored.Name);
        }
    }

    private Task<bool> StageAsync(ModList list) =>
        _libraryCommands.StageActiveOrderAsync([.. list.Mods.Select(mod => mod.UniqueModName)]);

    // Before another list replaces the Active list: changes not applied yet are applied or discarded, as the user
    // chooses. Returns whether to go on.
    private async Task<bool> ResolveChangesAsync(string nextList)
    {
        if (!_library.HasChanges)
        {
            return !_sync.IsCurrentListOutOfStep || await ResolveOutOfStepAsync(nextList);
        }

        var count = _library.ChangeCount;
        var choice = await _dialogs.ChooseAsync(
            DialogKind.Question,
            "Apply your changes first?",
            string.Create(
                CultureInfo.CurrentCulture,
                $"The Active list has {count} {(count == 1 ? "change" : "changes")} that aren't applied to the game yet. Apply them to “{CurrentName}” before switching to “{nextList}”, or discard them?"),
            [
                new DialogChoice<ListSwitchChoice>("Apply and switch", ListSwitchChoice.ApplyAndSwitch),
                new DialogChoice<ListSwitchChoice>("Discard and switch", ListSwitchChoice.DiscardAndSwitch),
                new DialogChoice<ListSwitchChoice>("Cancel", ListSwitchChoice.Cancel),
            ]);
        return choice switch
        {
            ListSwitchChoice.ApplyAndSwitch => await _libraryCommands.SaveChangesAsync(),
            ListSwitchChoice.DiscardAndSwitch => true,
            _ => false,
        };
    }

    // Nothing is staged, but the mods active in the game aren't what the current list holds (a clean install's empty
    // "Default", mods changed outside QMM): they are stored in the current list, or left out of it, as the user chooses,
    // so loading a list never drops them unasked. Reloading the current list itself either keeps them (stored, no load)
    // or loads the list as it was saved. Returns whether to go on.
    private async Task<bool> ResolveOutOfStepAsync(string nextList)
    {
        var current = CurrentName;
        var reload = ModList.NameComparer.Equals(current, nextList);
        var message = reload
            ? $"The mods active in the game differ from “{current}”. Save them to “{current}”, or load “{current}” as it was saved, replacing them?"
            : $"The mods active in the game aren't stored in “{current}”. Save them to “{current}” before switching to “{nextList}”, or switch without saving them?";
        var choice = await _dialogs.ChooseAsync(
            DialogKind.Question,
            "Save the active mods first?",
            message,
            [
                new DialogChoice<OutOfStepListChoice>(reload ? "Save to list" : "Save and switch", OutOfStepListChoice.SaveToList),
                new DialogChoice<OutOfStepListChoice>(reload ? "Load list" : "Switch without saving", OutOfStepListChoice.LoadWithoutSaving),
                new DialogChoice<OutOfStepListChoice>("Cancel", OutOfStepListChoice.Cancel),
            ]);
        return choice switch
        {
            OutOfStepListChoice.SaveToList => await _sync.StoreAppliedOrderAsync() && !reload,
            OutOfStepListChoice.LoadWithoutSaving => true,
            _ => false,
        };
    }

    /// <inheritdoc />
    public async Task NewEmptyAsync()
    {
        if (await _dialogs.ShowDialogAsync(new ModListNameViewModel(NewPrompt, [.. _session.Lists.Select(list => list.Name)], string.Empty)) is not { } name
            || !await ResolveChangesAsync(name)
            || !await _libraryCommands.StageActiveOrderAsync([]))
        {
            return;
        }

        var list = new ModList(name, []);
        await _saves.TrySaveAsync(() => _session.PutAsCurrentAsync(list));
        await _sync.ApplyLoadedListAsync(list);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Created the empty mod list {ModList}", name);
        }
    }

    /// <inheritdoc />
    public async Task CopyCurrentAsync()
    {
        if (_session.CurrentList is not { } list)
        {
            return;
        }

        var copy = list with { Name = _composer.UniqueName(list.Name + CopySuffix, _session.Lists) };
        await _saves.TrySaveAsync(() => _session.PutAsCurrentAsync(copy));
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Copied the mod list {ModList} to {Copy}", list.Name, copy.Name);
        }
    }

    /// <inheritdoc />
    public async Task RenameCurrentAsync()
    {
        if (ChangeableList is not { } list)
        {
            return;
        }

        var prompt = new ModListNamePrompt("Rename mod list", $"Rename “{list.Name}”", "The list keeps its mods.", "Rename");
        var others = _session.Lists.Where(item => !ReferenceEquals(item, list)).Select(item => item.Name).ToList();
        if (await _dialogs.ShowDialogAsync(new ModListNameViewModel(prompt, others, list.Name)) is not { } name)
        {
            return;
        }

        await _saves.TrySaveAsync(() => _session.RenameAsync(list.Name, name));
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Renamed the mod list {ModList} to {NewName}", list.Name, name);
        }
    }

    /// <inheritdoc />
    public async Task DeleteCurrentAsync()
    {
        if (ChangeableList is not { } list
            || !await _dialogs.ConfirmAsync(
                "Delete mod list",
                $"Delete the mod list “{list.Name}”? Its saved mods are forgotten; the installed mods stay. QMM switches to “{ModListNames.Default}” and applies it to the game{(_library.HasChanges ? "; changes not applied yet are discarded" : string.Empty)}.",
                "Delete",
                "Cancel"))
        {
            return;
        }

        await _saves.TrySaveAsync(() => _session.DeleteAsync(list.Name));
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Deleted the mod list {ModList}", list.Name);
        }

        // "Default" is current now (also when the lists file couldn't be written), and loading it applies it to the game.
        if (_session.CurrentList is { } fallback)
        {
            await LoadListAsync(fallback);
        }
    }

    /// <inheritdoc />
    public async Task SaveAsNewAsync()
    {
        if (!_library.IsLoadOrderKnown)
        {
            await _dialogs.ShowMessageAsync(
                "Save mod list",
                "The load order isn't known yet: set the game data folder and refresh, then save the list.");
            return;
        }

        if (await AskNameAsync() is not { } name)
        {
            return;
        }

        var list = Compose(name);
        if (await _saves.TrySaveAsync(() => _session.PutAsCurrentAsync(list)))
        {
            await _sync.SaveForNewListAsync(list);
        }
    }

    // The new list's name; the box starts with the default name only while no list is current.
    private Task<string?> AskNameAsync() =>
        _dialogs.ShowDialogAsync(new ModListNameViewModel(
            SaveAsPrompt,
            [.. _session.Lists.Select(list => list.Name)],
            _session.Current is null ? ModListNames.Default : string.Empty));

    // The imported list is stored even when the user then keeps the changes not applied yet (Cancel): it is in the
    // menu, ready to load.
    /// <inheritdoc />
    public async Task ImportAsync()
    {
        if (await _transfer.ImportAsync() is not { } imported)
        {
            return;
        }

        var list = imported with { Name = _composer.UniqueName(imported.Name, _session.Lists) };
        if (await _saves.TrySaveAsync(() => _session.PutAsync(list)) && await ResolveChangesAsync(list.Name))
        {
            await LoadListAsync(list);
        }
    }

    /// <inheritdoc />
    public Task ExportAsync()
    {
        var name = CurrentName;
        return _transfer.ExportAsync(name, () => Compose(name));
    }
}