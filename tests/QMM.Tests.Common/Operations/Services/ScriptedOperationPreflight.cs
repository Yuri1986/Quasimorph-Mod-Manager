using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;
using QMM.Core.Operations.Services;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Common.Operations.Services;

/// <summary>
/// An <see cref="IOperationPreflight" /> over the real requirements catalogue whose settings are all valid until
/// <see cref="InvalidModsFolder" /> is set. The game is never running.
/// </summary>
public sealed class ScriptedOperationPreflight : IOperationPreflight
{
    private readonly OperationRequirementsCatalogue _catalogue = new();

    /// <summary>
    /// Makes the mods folder setting invalid.
    /// </summary>
    public bool InvalidModsFolder { get; set; }

    /// <inheritdoc />
    public Task<OperationCheckResult> CheckAsync(Operation operation, CancellationToken cancellationToken)
    {
        var requirements = _catalogue.Get(operation);
        IReadOnlyList<SettingValidationResult> invalid = InvalidModsFolder && requirements.Settings.Contains(SettingKey.ModsFolder)
            ? CheckRequiredSettings()
            : [];
        return Task.FromResult(new OperationCheckResult(requirements, invalid, null));
    }

    /// <inheritdoc />
    public IReadOnlyList<SettingValidationResult> CheckRequiredSettings() =>
        InvalidModsFolder ? [new SettingValidationResult(SettingKey.ModsFolder, false, "Mods folder: not set", null)] : [];
}