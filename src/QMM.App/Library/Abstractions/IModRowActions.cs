using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// What a library row's own commands do: the library view model runs them through the operation guard and writes
/// <c>modprefs.json</c>.
/// </summary>
public interface IModRowActions
{
    /// <summary>
    /// Enables a disabled mod, or disables an enabled one.
    /// </summary>
    Task ToggleEnabledAsync(ModRowViewModel row);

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