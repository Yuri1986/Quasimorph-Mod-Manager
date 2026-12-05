using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Common.Operations.Services;

/// <summary>
/// An <see cref="IOperationGuard" /> that answers <see cref="Decision" /> and records the operations it was asked
/// about.
/// </summary>
public sealed class ScriptedOperationGuard : IOperationGuard
{
    private readonly List<Operation> _requests = [];

    /// <summary>
    /// The answer to every request. Defaults to proceed.
    /// </summary>
    public GuardDecision Decision { get; set; } = GuardDecision.Proceed;

    /// <summary>
    /// When set, every request waits for this answer instead of <see cref="Decision" />, like a guard dialog that is
    /// still open.
    /// </summary>
    public TaskCompletionSource<GuardDecision>? PendingAnswer { get; set; }

    /// <summary>
    /// The operations asked about, oldest first.
    /// </summary>
    public IReadOnlyList<Operation> Requests => _requests;

    /// <inheritdoc />
    public Task<GuardDecision> EnsureAsync(Operation operation, CancellationToken cancellationToken = default)
    {
        _requests.Add(operation);
        return PendingAnswer?.Task ?? Task.FromResult(Decision);
    }
}