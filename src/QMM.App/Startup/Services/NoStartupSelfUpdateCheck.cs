using QMM.App.Startup.Abstractions;

namespace QMM.App.Startup.Services;

/// <summary>
/// The <see cref="IStartupSelfUpdateCheck" /> until QMM's self-update (F22) exists: it finds nothing and never
/// restarts.
/// </summary>
public sealed class NoStartupSelfUpdateCheck : IStartupSelfUpdateCheck
{
    /// <inheritdoc />
    public Task<bool> RunAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);
}