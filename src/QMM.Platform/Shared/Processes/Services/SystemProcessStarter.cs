using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.Shared.Processes.Services;

/// <summary>
/// <see cref="IProcessStarter" /> on top of <see cref="System.Diagnostics.Process" />, without redirected streams. The
/// same code works on every OS.
/// </summary>
public sealed class SystemProcessStarter : SystemProcessLauncherBase, IProcessStarter
{
    /// <inheritdoc />
    public Task<IStartedProcess> StartAsync(ProcessRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IStartedProcess>(new SystemStartedProcess(Start(request, redirectStreams: false)));
    }
}