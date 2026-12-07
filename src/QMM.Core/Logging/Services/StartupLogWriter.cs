using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.Core.Host.Abstractions;
using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Versioning.Abstractions;

namespace QMM.Core.Logging.Services;

/// <summary>
/// <see cref="IStartupLogWriter" /> that logs each setting by name. Only <see cref="QmmSettings" /> properties are
/// logged, so a secret (the GitHub token) can't slip in: the token is logged as set or not set.
/// </summary>
public sealed class StartupLogWriter : IStartupLogWriter
{
    private readonly ILogger<StartupLogWriter> _logger;
    private readonly IVersionProvider _version;
    private readonly IRuntimeInfo _runtime;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly ISettingsFileReader _settingsFile;
    private readonly IGitHubTokenStatus _gitHubToken;
    private readonly ILogSession _session;

    public StartupLogWriter(
        ILogger<StartupLogWriter> logger,
        IVersionProvider version,
        IRuntimeInfo runtime,
        IOptionsMonitor<QmmSettings> settings,
        ISettingsFileReader settingsFile,
        IGitHubTokenStatus gitHubToken,
        ILogSession session)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(runtime);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(settingsFile);
        ArgumentNullException.ThrowIfNull(gitHubToken);
        ArgumentNullException.ThrowIfNull(session);
        _logger = logger;
        _version = version;
        _runtime = runtime;
        _settings = settings;
        _settingsFile = settingsFile;
        _gitHubToken = gitHubToken;
        _session = session;
    }

    /// <inheritdoc />
    public void Write()
    {
        // The logging pipeline writes this category at Information whatever the Log level setting says.
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("QMM {Version} starting", _version.InformationalVersion);
            _logger.LogInformation(
                "OS {OS}, RID {RuntimeIdentifier}, {Framework}",
                _runtime.OSDescription,
                _runtime.RuntimeIdentifier,
                _runtime.FrameworkDescription);
        }

        if (_session.Target.Status != LogTargetStatus.Configured)
        {
            _logger.LogWarning("{LogProblem}", _session.Target.Problem);
        }

        if (_settingsFile.LastResult is { Problem: { } problem })
        {
            _logger.LogWarning("{SettingsProblem}", problem);
        }

        foreach (var (key, value) in Describe(_settings.CurrentValue))
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Setting {SettingName} = {SettingValue}", key.ToString(), value);
            }
        }
    }

    private IEnumerable<(SettingKey Key, string Value)> Describe(QmmSettings settings) =>
    [
        (SettingKey.GameFolder, settings.GameFolder ?? string.Empty),
        (SettingKey.ModsFolder, settings.ModsFolder ?? string.Empty),
        (SettingKey.GameDataFolder, settings.GameDataFolder ?? string.Empty),
        (SettingKey.SteamCmdFolder, settings.SteamCmdFolder ?? string.Empty),
        (SettingKey.SteamCmdBusyRetries, Format(settings.SteamCmdBusyRetries)),
        (SettingKey.GameProcessNames, string.Join(", ", settings.GameProcessNames)),
        (SettingKey.LaunchCommand, settings.LaunchCommand ?? string.Empty),
        (SettingKey.ModFolderNaming, settings.ModFolderNaming.ToString()),
        (SettingKey.GitHubToken, _gitHubToken.IsSet ? "set" : "not set"),
        (SettingKey.CheckQmmUpdatesOnStartup, Format(settings.CheckQmmUpdatesOnStartup)),
        (SettingKey.CheckModUpdatesOnStartup, Format(settings.CheckModUpdatesOnStartup)),
        (SettingKey.QmmUpdateChannel, settings.QmmUpdateChannel.ToString()),
        (SettingKey.WorkshopStartPage, settings.WorkshopStartPage ?? string.Empty),
        (SettingKey.Theme, settings.Theme.ToString()),
        (SettingKey.Accent, settings.Accent.ToString()),
        (SettingKey.LogFolder, settings.LogFolder ?? string.Empty),
        (SettingKey.LogFileSizeLimitBytes, Format(settings.LogFileSizeLimitBytes)),
        (SettingKey.LogRetentionDays, Format(settings.LogRetentionDays)),
        (SettingKey.LogLevel, settings.LogLevel.ToString()),
    ];

    private static string Format(bool value) => value ? "true" : "false";

    private static string Format(long value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}