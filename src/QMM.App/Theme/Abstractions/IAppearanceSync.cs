using QMM.Core.Settings.Models;

namespace QMM.App.Theme.Abstractions;

/// <summary>
/// Keeps the app's look in step with the Theme and Accent settings.
/// </summary>
public interface IAppearanceSync
{
    /// <summary>
    /// Applies the current settings, then again whenever they change. Call it once, on the UI thread.
    /// </summary>
    void Start();

    /// <summary>
    /// Shows <paramref name="theme" /> and <paramref name="accent" /> without saving them, for the wizard's "Pick a
    /// look" step. Call it on the UI thread.
    /// </summary>
    void Preview(ThemeSetting theme, AccentSetting accent);

    /// <summary>
    /// Ends a preview: applies the saved settings again. Call it on the UI thread.
    /// </summary>
    void EndPreview();
}