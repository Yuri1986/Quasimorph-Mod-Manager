using QMM.Core.Operations.Models;
using QMM.Core.Settings.Models;

namespace QMM.Core.Operations.Abstractions;

/// <summary>
/// The settings each operation needs and whether it needs the game closed, so commands name an operation instead of
/// listing settings.
/// </summary>
public interface IOperationRequirementsCatalogue
{
    /// <summary>
    /// What <paramref name="operation" /> needs, with "Game process names" added when it needs the game closed.
    /// </summary>
    OperationRequirements Get(Operation operation);

    /// <summary>
    /// Every setting that some operation needs, in <see cref="SettingKey" /> order. The setup banner lists the
    /// invalid ones.
    /// </summary>
    IReadOnlyList<SettingKey> RequiredSettings { get; }
}