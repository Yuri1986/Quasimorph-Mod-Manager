namespace QMM.App.Lifetime.Abstractions;

/// <summary>
/// Ends the application.
/// </summary>
public interface IApplicationLifetimeService
{
    /// <summary>
    /// Shuts the application down with <paramref name="exitCode" />.
    /// </summary>
    void Shutdown(int exitCode = 0);
}