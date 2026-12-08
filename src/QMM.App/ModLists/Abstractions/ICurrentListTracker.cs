namespace QMM.App.ModLists.Abstractions;

/// <summary>
/// Keeps the current mod list and the library in step between saves (spec "Mod lists"): Save lights when mods of the
/// current list were removed during this run, and mods of the current list installed during this run join the Active
/// list. Register it as a singleton: it remembers which mods it has seen installed.
/// </summary>
public interface ICurrentListTracker
{
    /// <summary>
    /// Starts following the library and the lists; later calls do nothing.
    /// </summary>
    void Start();
}