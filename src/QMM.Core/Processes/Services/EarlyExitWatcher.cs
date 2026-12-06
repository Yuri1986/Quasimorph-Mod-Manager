using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Core.Processes.Services;

/// <summary>
/// <see cref="IEarlyExitWatcher" /> on <see cref="IProcessStarter" />, timed by <see cref="TimeProvider" />.
/// </summary>
public sealed class EarlyExitWatcher : IEarlyExitWatcher
{
    private readonly IProcessStarter _starter;
    private readonly TimeProvider _time;

    /// <summary>Creates the watcher.</summary>
    public EarlyExitWatcher(IProcessStarter starter, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(starter);
        ArgumentNullException.ThrowIfNull(time);
        _starter = starter;
        _time = time;
    }

    /// <inheritdoc />
    public async Task<int?> StartAndWatchAsync(ProcessRequest request, TimeSpan wait, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        using var process = await _starter.StartAsync(request, cancellationToken).ConfigureAwait(false);
        using var timeout = new CancellationTokenSource(wait, _time);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, cancellationToken);
        try
        {
            return await process.WaitForExitAsync(linked.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // The caller's cancellation is reported with the caller's token.
            cancellationToken.ThrowIfCancellationRequested();

            // Still running after the wait: it started.
            return null;
        }
    }
}