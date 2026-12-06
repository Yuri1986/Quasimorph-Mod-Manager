using QMM.App.Shell.Abstractions;
using QMM.Core.Logging.Abstractions;
using QMM.Core.Settings.Abstractions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="IStartupStatusNotes" /> for the settings file and the log folder.
/// </summary>
public sealed class StartupStatusNotes : IStartupStatusNotes
{
    private readonly ISettingsFileReader _settingsFile;
    private readonly ILogSession _logSession;
    private readonly IStatusNotes _notes;

    public StartupStatusNotes(
        ISettingsFileReader settingsFile,
        ILogSession logSession,
        IStatusNotes notes)
    {
        ArgumentNullException.ThrowIfNull(settingsFile);
        ArgumentNullException.ThrowIfNull(logSession);
        ArgumentNullException.ThrowIfNull(notes);
        _settingsFile = settingsFile;
        _logSession = logSession;
        _notes = notes;
    }

    /// <inheritdoc />
    public void Publish()
    {
        if (_settingsFile.LastResult is { Problem: { } settingsProblem })
        {
            _notes.Add(settingsProblem);
        }

        if (_logSession.Target.Problem is { } logProblem)
        {
            _notes.Add(logProblem);
        }
    }
}