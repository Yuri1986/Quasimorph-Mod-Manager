using QMM.Core.Operations.Models;
using QMM.Core.Settings.Models;

namespace QMM.Core.Operations.Abstractions;

/// <summary>
/// Checks whether operations may start: their settings, and whether the game is running. It changes nothing.
/// </summary>
public interface IOperationPreflight
{
    /// <summary>
    /// Validates <paramref name="operation" />'s settings against the current settings and, when they are valid and
    /// the operation needs the game closed, looks for the running game.
    /// </summary>
    Task<OperationCheckResult> CheckAsync(Operation operation, CancellationToken cancellationToken);

    /// <summary>
    /// Validates every setting that some operation needs (for the setup banner).
    /// </summary>
    /// <returns>The invalid settings, in <see cref="SettingKey" /> order; empty when all are valid.</returns>
    IReadOnlyList<SettingValidationResult> CheckRequiredSettings();
}