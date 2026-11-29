using QMM.Core.Processes.Models;
using QMM.Core.Settings.Models;

namespace QMM.Core.Operations.Models;

/// <summary>
/// The outcome of checking whether an operation may start.
/// </summary>
/// <param name="Requirements">What the operation needs.</param>
/// <param name="InvalidSettings">The required settings that are missing or invalid, with their reasons.</param>
/// <param name="RunningGame">
/// The game's process when the operation needs the game closed and it is running; otherwise <see langword="null" />.
/// The game isn't looked for while a setting is invalid.
/// </param>
public sealed record OperationCheckResult(
    OperationRequirements Requirements,
    IReadOnlyList<SettingValidationResult> InvalidSettings,
    RunningProcessInfo? RunningGame)
{
    /// <summary>
    /// Whether the operation may start.
    /// </summary>
    public bool CanStart => InvalidSettings.Count == 0 && RunningGame is null;
}