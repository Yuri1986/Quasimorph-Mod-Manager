namespace QMM.App.ModLists.Abstractions;

/// <summary>
/// Keeps the current mod list and the library in step between saves (spec "Mod lists"): Save lights when mods of the
/// current list were removed during this run, and mods of the current list installed during this run join the Active
/// list. Register it as a singleton: it remembers which mods it has seen installed.
/// </summary>
public interface ICurrentListTracker
{
    /// <summary>
    /// The UniqueModNames of the current list's missing mods: those not installed now nor at any scan since the list was
    /// loaded (or since QMM started). The list keeps them when Apply to game writes it, so they can still join the
    /// Active list once installed; mods removed since then aren't among them.
    /// </summary>
    IReadOnlyList<string> MissingNames { get; }

    /// <summary>
    /// Starts following the library and the lists; later calls do nothing.
    /// </summary>
    void Start();

    /// <summary>
    /// A list was just loaded and made current: its mods that aren't installed now are missing mods, not removed ones
    /// (no change to apply), even when they were installed earlier in this run.
    /// </summary>
    void ListLoaded();
}