using System.Text;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Settings.Abstractions;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;

namespace QMM.App.Operations.Services;

/// <summary>
/// <see cref="IOperationGuard" /> that checks through <see cref="IOperationPreflight" /> and explains a refusal in an
/// error dialog.
/// </summary>
public sealed class OperationGuard : IOperationGuard
{
    /// <summary>
    /// The error dialog's button that opens the settings.
    /// </summary>
    public const string OpenSettingsButton = "Open settings";

    /// <summary>
    /// The error dialog's button that only closes it.
    /// </summary>
    public const string CloseButton = DialogTexts.CloseButton;

    private readonly IOperationPreflight _preflight;
    private readonly IDialogService _dialogs;
    private readonly ISettingsWindowOpener _settingsWindow;
    private readonly ILogger<OperationGuard> _logger;

    public OperationGuard(
        IOperationPreflight preflight,
        IDialogService dialogs,
        ISettingsWindowOpener settingsWindow,
        ILogger<OperationGuard> logger)
    {
        ArgumentNullException.ThrowIfNull(preflight);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(settingsWindow);
        ArgumentNullException.ThrowIfNull(logger);
        _preflight = preflight;
        _dialogs = dialogs;
        _settingsWindow = settingsWindow;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<GuardDecision> EnsureAsync(Operation operation, CancellationToken cancellationToken = default)
    {
        var check = await _preflight.CheckAsync(operation, cancellationToken);
        if (check.CanStart)
        {
            return GuardDecision.Proceed;
        }

        var title = $"Can't {check.Requirements.Action}";
        if (check.InvalidSettings.Count > 0)
        {
            var reasons = check.InvalidSettings.Select(result => result.Reason ?? result.Key.ToString()).ToList();
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Refused {Operation}: invalid settings {Reasons}",
                    operation,
                    string.Join("; ", reasons));
            }

            var clicked = await _dialogs.ShowErrorAsync(title, SettingsMessage(reasons), [OpenSettingsButton, CloseButton]);
            if (clicked == OpenSettingsButton)
            {
                await _settingsWindow.OpenAsync();
            }
        }
        else if (check.RunningGame is { } game)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Refused {Operation}: the game is running as {ProcessName} ({ProcessId})",
                    operation,
                    game.Name,
                    game.Id);
            }

            await _dialogs.ShowErrorAsync(
                title,
                $"Quasimorph is running ({game.Name}). Close the game and try again.");
        }

        return GuardDecision.Refused;
    }

    private static string SettingsMessage(IEnumerable<string> reasons)
    {
        var message = new StringBuilder("Fix these settings first:");
        message.AppendLine();
        foreach (var reason in reasons)
        {
            message.AppendLine().Append("• ").Append(reason);
        }

        return message.ToString();
    }
}