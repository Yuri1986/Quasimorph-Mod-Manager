using QMM.App.Lifetime.Abstractions;

namespace QMM.Tests.Common.Lifetime.Services;

/// <summary>
/// <see cref="IApplicationLifetimeService" /> that records shutdown requests instead of exiting.
/// </summary>
public sealed class RecordingLifetime : IApplicationLifetimeService
{
    /// <summary>
    /// The exit codes passed to <see cref="Shutdown" />, in order.
    /// </summary>
    public List<int> ShutdownCalls { get; } = [];

    /// <inheritdoc />
    public void Shutdown(int exitCode = 0) => ShutdownCalls.Add(exitCode);
}