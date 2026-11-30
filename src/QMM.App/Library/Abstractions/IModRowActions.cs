using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// What a library row's own commands do: the library view model runs them through the operation guard and writes
/// <c>modprefs.json</c>, or hands updates to the mod update commands.
/// </summary>
public interface IModRowActions
{
    /// <summary>
    /// Enables a disabled mod, or disables an enabled one.
    /// </summary>
    Task ToggleEnabledAsync(ModRowViewModel row);

    /// <summary>
    /// Updates an outdated mod (the Update operation).
    /// </summary>
    Task UpdateAsync(ModRowViewModel row);

    /// <summary>
    /// Reinstalls a mod with an unknown baseline, so it gets one (the Sync unknown operation).
    /// </summary>
    Task SyncAsync(ModRowViewModel row);

    /// <summary>
    /// Moves the mod one place earlier in the load order.
    /// </summary>
    Task MoveUpAsync(ModRowViewModel row);

    /// <summary>
    /// Moves the mod one place later in the load order.
    /// </summary>
    Task MoveDownAsync(ModRowViewModel row);

    /// <summary>
    /// Removes the mod (guarded and confirmed), then scans again.
    /// </summary>
    Task RemoveAsync(ModRowViewModel row);
}