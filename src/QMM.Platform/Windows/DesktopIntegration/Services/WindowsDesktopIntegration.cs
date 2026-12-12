using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.DesktopIntegration.Models;

namespace QMM.Platform.Windows.DesktopIntegration.Services;

/// <summary>
/// <see cref="IDesktopIntegration" /> on Windows: QMM's installer creates and removes the Start menu and desktop
/// shortcuts (ADR 0014), so QMM manages none of its own.
/// </summary>
public sealed class WindowsDesktopIntegration : IDesktopIntegration
{
    /// <inheritdoc />
    public bool IsAvailable => false;

    /// <inheritdoc />
    public Task<DesktopIntegrationState> GetStateAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(DesktopIntegrationState.None);

    /// <inheritdoc />
    public Task ApplyAsync(DesktopIntegrationState wanted, CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <inheritdoc />
    public Task RefreshAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}