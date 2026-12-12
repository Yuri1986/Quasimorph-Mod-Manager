using QMM.App.Shell.Abstractions;
using QMM.Core.Logging.Abstractions;
using QMM.Core.Settings.Abstractions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="IStartupStatusNotes" /> for the settings file, rejected setting overrides and the log folder.
/// </summary>
public sealed class StartupStatusNotes : IStartupStatusNotes
{
    private readonly ISettingsFileReader _settingsFile;
    private readonly IRejectedSettingOverrides _rejectedOverrides;
    private readonly ILogSession _logSession;
    private readonly IStatusNotes _notes;

    public StartupStatusNotes(
        ISettingsFileReader settingsFile,
        IRejectedSettingOverrides rejectedOverrides,
        ILogSession logSession,
        IStatusNotes notes)
    {
        ArgumentNullException.ThrowIfNull(settingsFile);
        ArgumentNullException.ThrowIfNull(rejectedOverrides);
        ArgumentNullException.ThrowIfNull(logSession);
        ArgumentNullException.ThrowIfNull(notes);
        _settingsFile = settingsFile;
        _rejectedOverrides = rejectedOverrides;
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

        foreach (var overrideProblem in _rejectedOverrides.Problems)
        {
            _notes.Add(overrideProblem);
        }

        if (_logSession.Target.Problem is { } logProblem)
        {
            _notes.Add(logProblem);
        }
    }
}