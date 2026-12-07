using QMM.App.Settings.ViewModels;

namespace QMM.App.Settings.Abstractions;

/// <summary>
/// Saves a settings form's changed values to <c>settings.json</c>.
/// </summary>
public interface ISettingsFormSaver
{
    /// <summary>
    /// Writes the values of <paramref name="changed" /> (read here, on the caller's thread). Tells the user when saving
    /// fails.
    /// </summary>
    /// <returns><see langword="false" /> when saving failed.</returns>
    Task<bool> SaveAsync(IReadOnlyList<SettingEditorViewModel> changed);
}