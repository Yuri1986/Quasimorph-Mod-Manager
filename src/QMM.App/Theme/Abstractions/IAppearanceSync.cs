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
}