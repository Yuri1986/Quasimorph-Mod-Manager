using Microsoft.Extensions.Options;

using QMM.Core.GameProcess.Abstractions;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Operations.Services;

/// <summary>
/// <see cref="IOperationPreflight" /> over the settings validators and the game-process detector.
/// </summary>
public sealed class OperationPreflight(
    IOperationRequirementsCatalogue catalogue,
    ISettingsValidationService validation,
    IGameProcessDetector gameDetector,
    IOptionsMonitor<QmmSettings> settings) : IOperationPreflight
{
    /// <inheritdoc />
    public async Task<OperationCheckResult> CheckAsync(Operation operation, CancellationToken cancellationToken)
    {
        var requirements = catalogue.Get(operation);
        var current = settings.CurrentValue;
        var invalid = Invalid(validation.Validate(current, [.. requirements.Settings]));
        if (invalid.Count > 0 || !requirements.RequiresGameClosed)
        {
            return new OperationCheckResult(requirements, invalid, null);
        }

        var runningGame = await gameDetector.FindRunningGameAsync(current.GameProcessNames, cancellationToken);
        return new OperationCheckResult(requirements, invalid, runningGame);
    }

    /// <inheritdoc />
    public IReadOnlyList<SettingValidationResult> CheckRequiredSettings() =>
        Invalid(validation.Validate([.. catalogue.RequiredSettings]));

    private static List<SettingValidationResult> Invalid(IEnumerable<SettingValidationResult> results) =>
        [.. results.Where(result => !result.IsValid)];
}