using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.DesktopIntegration.Models;

namespace QMM.Tests.Common.DesktopIntegration.Services;

/// <summary>
/// Keeps the entries' state in memory, records what was applied, and fails on request.
/// </summary>
public sealed class FakeDesktopIntegration : IDesktopIntegration
{
    /// <inheritdoc />
    public bool IsAvailable { get; set; }

    /// <summary>
    /// The entries that "exist".
    /// </summary>
    public DesktopIntegrationState State { get; set; } = DesktopIntegrationState.None;

    /// <summary>
    /// The states passed to <see cref="ApplyAsync" />, in order.
    /// </summary>
    public List<DesktopIntegrationState> Applied { get; } = [];

    /// <summary>
    /// When set, <see cref="ApplyAsync" /> throws it instead of changing anything.
    /// </summary>
    public Exception? Failure { get; set; }

    /// <summary>
    /// How often <see cref="RefreshAsync" /> ran.
    /// </summary>
    public int RefreshCount { get; private set; }

    /// <inheritdoc />
    public Task<DesktopIntegrationState> GetStateAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(IsAvailable ? State : DesktopIntegrationState.None);

    /// <inheritdoc />
    public Task ApplyAsync(DesktopIntegrationState wanted, CancellationToken cancellationToken = default)
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        Applied.Add(wanted);
        State = wanted;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        RefreshCount++;
        return Task.CompletedTask;
    }
}