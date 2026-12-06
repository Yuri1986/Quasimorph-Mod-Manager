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
public sealed class OperationPreflight : IOperationPreflight
{
    private readonly IOperationRequirementsCatalogue _catalogue;
    private readonly ISettingsValidationService _validation;
    private readonly IGameProcessDetector _gameDetector;
    private readonly IOptionsMonitor<QmmSettings> _settings;

    public OperationPreflight(
        IOperationRequirementsCatalogue catalogue,
        ISettingsValidationService validation,
        IGameProcessDetector gameDetector,
        IOptionsMonitor<QmmSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(validation);
        ArgumentNullException.ThrowIfNull(gameDetector);
        ArgumentNullException.ThrowIfNull(settings);
        _catalogue = catalogue;
        _validation = validation;
        _gameDetector = gameDetector;
        _settings = settings;
    }

    /// <inheritdoc />
    public async Task<OperationCheckResult> CheckAsync(Operation operation, CancellationToken cancellationToken)
    {
        var requirements = _catalogue.Get(operation);
        var current = _settings.CurrentValue;
        var invalid = Invalid(_validation.Validate(current, [.. requirements.Settings]));
        if (invalid.Count > 0 || !requirements.RequiresGameClosed)
        {
            return new OperationCheckResult(requirements, invalid, null);
        }

        var runningGame = await _gameDetector.FindRunningGameAsync(current.GameProcessNames, cancellationToken).ConfigureAwait(false);
        return new OperationCheckResult(requirements, invalid, runningGame);
    }

    /// <inheritdoc />
    public IReadOnlyList<SettingValidationResult> CheckRequiredSettings() =>
        Invalid(_validation.Validate([.. _catalogue.RequiredSettings]));

    private static List<SettingValidationResult> Invalid(IEnumerable<SettingValidationResult> results) =>
        [.. results.Where(result => !result.IsValid)];
}