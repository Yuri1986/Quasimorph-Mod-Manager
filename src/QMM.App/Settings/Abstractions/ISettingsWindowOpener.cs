namespace QMM.App.Settings.Abstractions;

/// <summary>
/// Opens the Settings window, for the guard's "Open settings" button and the setup banner.
/// </summary>
public interface ISettingsWindowOpener
{
    /// <summary>
    /// Opens the Settings window and completes when it closes.
    /// </summary>
    Task OpenAsync();
}