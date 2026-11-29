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
public sealed class FirstRunCheck(
    IOperationPreflight preflight,
    ISettingsFileReader settingsFile,
    IFirstRunWizardOpener wizard,
    ILogger<FirstRunCheck> logger) : IFirstRunCheck
{
    /// <inheritdoc />
    public async Task RunAsync()
    {
        // Validating first makes sure the settings file has been read.
        var invalid = preflight.CheckRequiredSettings();
        var missingFile = settingsFile.LastResult?.Status == SettingsFileStatus.Missing;
        if (!missingFile && invalid.Count == 0)
        {
            return;
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "Opening the first-run wizard: {Reason}",
                missingFile ? "no settings file" : $"invalid settings {string.Join(", ", invalid.Select(r => r.Key))}");
        }

        await wizard.OpenAsync();
    }
}