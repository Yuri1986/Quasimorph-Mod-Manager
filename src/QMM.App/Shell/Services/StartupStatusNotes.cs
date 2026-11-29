using QMM.App.Shell.Abstractions;
using QMM.Core.Logging.Abstractions;
using QMM.Core.Settings.Abstractions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="IStartupStatusNotes" /> for the settings file and the log folder.
/// </summary>
public sealed class StartupStatusNotes(
    ISettingsFileReader settingsFile,
    ILogSession logSession,
    IStatusNotes notes) : IStartupStatusNotes
{
    /// <inheritdoc />
    public void Publish()
    {
        if (settingsFile.LastResult is { Problem: { } settingsProblem })
        {
            notes.Add(settingsProblem);
        }

        if (logSession.Target.Problem is { } logProblem)
        {
            notes.Add(logProblem);
        }
    }
}