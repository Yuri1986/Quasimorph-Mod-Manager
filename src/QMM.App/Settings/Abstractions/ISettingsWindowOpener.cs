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

    /// <summary>
    /// Raised on the UI thread each time the Settings window closes, saved or not, before any wizard it asked for
    /// opens. A folder made there with "Create folder" changes no setting, so the setup banner re-checks on this.
    /// </summary>
    event EventHandler? Closed;
}