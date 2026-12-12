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
/// <see cref="IStartupLogWriter" /> that logs each setting of the <see cref="ISettingsCatalog" /> by name. Only
/// <see cref="QmmSettings" /> properties are logged, so a secret (the GitHub token) can't slip in: the token is logged
/// as set or not set.
/// </summary>
public sealed class StartupLogWriter : IStartupLogWriter
{
    private readonly ILogger<StartupLogWriter> _logger;
    private readonly IVersionProvider _version;
    private readonly IRuntimeInfo _runtime;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly ISettingsFileReader _settingsFile;
    private readonly IRejectedSettingOverrides _rejectedOverrides;
    private readonly IGitHubTokenStatus _gitHubToken;
    private readonly ILogSession _session;
    private readonly ISettingsCatalog _catalog;

    public StartupLogWriter(
        ILogger<StartupLogWriter> logger,
        IVersionProvider version,
        IRuntimeInfo runtime,
        IOptionsMonitor<QmmSettings> settings,
        ISettingsFileReader settingsFile,
        IRejectedSettingOverrides rejectedOverrides,
        IGitHubTokenStatus gitHubToken,
        ILogSession session,
        ISettingsCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(runtime);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(settingsFile);
        ArgumentNullException.ThrowIfNull(rejectedOverrides);
        ArgumentNullException.ThrowIfNull(gitHubToken);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(catalog);
        _logger = logger;
        _version = version;
        _runtime = runtime;
        _settings = settings;
        _settingsFile = settingsFile;
        _rejectedOverrides = rejectedOverrides;
        _gitHubToken = gitHubToken;
        _session = session;
        _catalog = catalog;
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

        foreach (var overrideProblem in _rejectedOverrides.Problems)
        {
            _logger.LogWarning("{SettingsProblem}", overrideProblem);
        }

        foreach (var (key, value) in Describe(_settings.CurrentValue))
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Setting {SettingName} = {SettingValue}", key.ToString(), value);
            }
        }
    }

    // Every setting of the catalogue; the token isn't in QmmSettings, and only whether it is set is logged.
    private IEnumerable<(SettingKey Key, string Value)> Describe(QmmSettings settings) =>
        _catalog.All.Select(definition => (definition.Key, Describe(definition, settings)));

    private string Describe(SettingDefinition definition, QmmSettings settings) => definition.Storage switch
    {
        // InSettings always sets FormatValue.
        SettingStorage.Settings => definition.FormatValue!(settings),
        SettingStorage.GitHubTokenStore => _gitHubToken.IsSet ? "set" : "not set",
        _ => throw new ArgumentOutOfRangeException(nameof(definition), definition.Storage, "Unknown setting storage."),
    };
}