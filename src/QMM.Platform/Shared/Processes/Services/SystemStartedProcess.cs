using System.Diagnostics;

using QMM.Core.Processes.Abstractions;

namespace QMM.Platform.Shared.Processes.Services;

/// <summary>
/// <see cref="IStartedProcess" /> for a <see cref="Process" /> started by <see cref="SystemProcessStarter" />.
/// Disposing releases the <see cref="Process" /> object only; the process keeps running.
/// </summary>
public sealed class SystemStartedProcess : IStartedProcess
{
    private readonly Process _process;

    public SystemStartedProcess(Process process)
    {
        ArgumentNullException.ThrowIfNull(process);
        _process = process;
    }

    /// <inheritdoc />
    public async Task<int> WaitForExitAsync(CancellationToken cancellationToken)
    {
        await _process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return _process.ExitCode;
    }

    /// <inheritdoc />
    public void Dispose() => _process.Dispose();
}