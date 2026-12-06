namespace QMM.App.Startup.Abstractions;

/// <summary>
/// One step that <see cref="IStartupCoordinator" /> runs once the main window is open. The steps run in the order
/// they are registered (<c>AddQmmAppStartup</c>).
/// </summary>
public interface IStartupStep
{
    /// <summary>
    /// The step's name in the log.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Whether the step runs again after the first-run wizard was finished (the startup scan, which is skipped while
    /// the settings are invalid).
    /// </summary>
    bool RunsAfterFirstRunWizard { get; }

    /// <summary>
    /// Runs the step. Starts on the UI thread.
    /// </summary>
    Task RunAsync(CancellationToken cancellationToken = default);
}