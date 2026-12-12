namespace QMM.App.ModLists.Abstractions;

/// <summary>
/// The workflows of the top bar's Mod list ▾ (spec "Mod lists"): loading, importing or creating a list, or the
/// fallback to "Default" after a delete, applies it to the game at once (issue #174); changes not applied yet are first
/// applied or discarded, as the user chooses. "Default" can't be renamed or deleted. A lists file that can't be saved is
/// shown as an error.
/// </summary>
public interface IModListSwitchWorkflow
{
    /// <summary>
    /// The current list's name ("Default" until the first Save).
    /// </summary>
    string CurrentName { get; }

    /// <summary>
    /// Whether a saved list is current (Copy).
    /// </summary>
    bool HasCurrentList { get; }

    /// <summary>
    /// Whether the current list may be renamed or deleted: a saved list other than "Default".
    /// </summary>
    bool CanChangeCurrentList { get; }

    /// <summary>
    /// Loads the list named <paramref name="name" />: makes its mods the Active list, applies it to the game and offers
    /// to queue the missing ones (or to remove them from the list).
    /// </summary>
    Task LoadAsync(string name);

    /// <summary>
    /// Save current as new list...: names the Active list as a new list, makes it current and saves.
    /// </summary>
    Task SaveAsNewAsync();

    /// <summary>
    /// Import from file...: adds a shared list and loads it (applied to the game).
    /// </summary>
    Task ImportAsync();

    /// <summary>
    /// Export to file...: writes the Active list, with Workshop and GitHub sources, as the current list.
    /// </summary>
    Task ExportAsync();

    /// <summary>
    /// New empty list...: a list with no active mods, made current; every installed mod becomes inactive, applied to the
    /// game.
    /// </summary>
    Task NewEmptyAsync();

    /// <summary>
    /// Copy current list: the saved current list under its name with "_Copy" appended, made current.
    /// </summary>
    Task CopyCurrentAsync();

    /// <summary>
    /// Rename current list...: asks for the new name.
    /// </summary>
    Task RenameCurrentAsync();

    /// <summary>
    /// Delete current list...: after a confirmation, deletes it and loads "Default" (applied to the game).
    /// </summary>
    Task DeleteCurrentAsync();
}