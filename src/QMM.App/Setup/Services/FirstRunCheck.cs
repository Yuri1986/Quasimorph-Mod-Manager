using Microsoft.Extensions.Logging;

using QMM.App.Setup.Abstractions;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.App.Setup.Services;

/// <summary>
/// <see cref="IFirstRunCheck" /> on the settings file's read status and the required settings (spec "First-run
/// wizard").
/// </summary>
public sealed class FirstRunCheck : IFirstRunCheck
{
    private readonly IOperationPreflight _preflight;
    private readonly ISettingsFileReader _settingsFile;
    private readonly IFirstRunWizardOpener _wizard;
    private readonly ILogger<FirstRunCheck> _logger;

    public FirstRunCheck(
        IOperationPreflight preflight,
        ISettingsFileReader settingsFile,
        IFirstRunWizardOpener wizard,
        ILogger<FirstRunCheck> logger)
    {
        ArgumentNullException.ThrowIfNull(preflight);
        ArgumentNullException.ThrowIfNull(settingsFile);
        ArgumentNullException.ThrowIfNull(wizard);
        ArgumentNullException.ThrowIfNull(logger);
        _preflight = preflight;
        _settingsFile = settingsFile;
        _wizard = wizard;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        // Validating first makes sure the settings file has been read.
        var invalid = _preflight.CheckRequiredSettings();
        var missingFile = _settingsFile.LastResult?.Status == SettingsFileStatus.Missing;
        if (!missingFile && invalid.Count == 0)
        {
            return;
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Opening the first-run wizard: {Reason}",
                missingFile ? "no settings file" : $"invalid settings {string.Join(", ", invalid.Select(r => r.Key))}");
        }

        await _wizard.OpenAsync(cancellationToken);
    }
}