namespace QMM.App.Shell.Abstractions;

/// <summary>
/// The "Setup incomplete" banner, as the setup status monitor fills it.
/// </summary>
public interface ISetupBanner
{
    /// <summary>
    /// Shows the banner for <paramref name="invalidSettings" />, or hides it when the list is empty. Call it on the
    /// UI thread.
    /// </summary>
    void Update(IReadOnlyList<string> invalidSettings);
}