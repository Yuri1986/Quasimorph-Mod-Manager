using QMM.App.Operations.Models;
using QMM.Core.Operations.Models;

namespace QMM.App.Operations.Abstractions;

/// <summary>
/// The one gate every mod-changing command passes before it runs (spec "Guard" and Rules 5–6). No command checks
/// settings or the game process on its own.
/// </summary>
public interface IOperationGuard
{
    /// <summary>
    /// Checks <paramref name="operation" />'s settings and, if it needs the game closed, whether the game is running.
    /// When a check fails it shows the error dialog that names each failing setting with its reason (with "Open
    /// settings" and "Close"), or says the game is running, and refuses.
    /// </summary>
    /// <returns><see cref="GuardDecision.Proceed" /> when the operation may start.</returns>
    Task<GuardDecision> EnsureAsync(Operation operation, CancellationToken cancellationToken = default);
}