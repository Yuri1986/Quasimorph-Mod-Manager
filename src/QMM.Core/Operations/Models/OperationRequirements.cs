using QMM.Core.Settings.Models;

namespace QMM.Core.Operations.Models;

/// <summary>
/// What an operation needs before it may start.
/// </summary>
/// <param name="Operation">The operation.</param>
/// <param name="Action">
/// What the operation does, in lower case so it reads after "Can't", for example "install mods".
/// </param>
/// <param name="Settings">The settings that must be valid, in the order the error dialog lists them.</param>
/// <param name="RequiresGameClosed">
/// Whether the game must not be running (spec Rule 5). Such an operation also needs the "Game process names" setting.
/// </param>
public sealed record OperationRequirements(
    Operation Operation,
    string Action,
    IReadOnlyList<SettingKey> Settings,
    bool RequiresGameClosed);