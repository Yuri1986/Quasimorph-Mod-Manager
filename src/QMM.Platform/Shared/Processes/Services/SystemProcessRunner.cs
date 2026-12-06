using System.ComponentModel;
using System.Diagnostics;

using Microsoft.Extensions.Logging;

using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.Shared.Processes.Services;

/// <summary>
/// <see cref="IProcessRunner" /> on top of <see cref="Process" />. The same code works on every OS.
/// </summary>
public sealed class SystemProcessRunner : SystemProcessLauncherBase, IProcessRunner
{
    // How long a cancelled run waits for the killed process (and its streams) before giving up on it.
    private static readonly TimeSpan KillWait = TimeSpan.FromSeconds(5);

    private readonly TimeProvider _time;
    private readonly ILogger<SystemProcessRunner> _logger;

    public SystemProcessRunner(TimeProvider time, ILogger<SystemProcessRunner> logger)
    {
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<int> RunAsync(
        ProcessRequest request,
        Action<ProcessOutputLine>? onOutput,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        using var process = Start(request, redirectStreams: true);
        var outputLock = new Lock();
        process.OutputDataReceived += (_, e) => Forward(ProcessOutputStream.StandardOutput, e.Data);
        process.ErrorDataReceived += (_, e) => Forward(ProcessOutputStream.StandardError, e.Data);

        // Programs that wait for input see end-of-file instead of hanging.
        process.StandardInput.Close();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            // Also waits until both redirected streams have been read to the end.
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            Kill(process, request);
            await WaitAfterKillAsync(process, request).ConfigureAwait(false);
            throw;
        }

        return process.ExitCode;

        void Forward(ProcessOutputStream stream, string? text)
        {
            // A null line marks the end of the stream.
            if (text is null || onOutput is null)
            {
                return;
            }

            lock (outputLock)
            {
                onOutput(new ProcessOutputLine(stream, text));
            }
        }
    }

    private void Kill(Process process, ProcessRequest request)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // It exited on its own in the meantime.
        }
        catch (Exception exception) when (exception is Win32Exception or AggregateException)
        {
            _logger.LogWarning(exception, "Couldn't kill all of {Program}'s processes after a cancel", request.FileName);
        }
    }

    // Bounded, so a cancel never hangs: a process that survived the kill, or a grandchild that keeps the output
    // streams open, is left behind.
    private async Task WaitAfterKillAsync(Process process, ProcessRequest request)
    {
        using var timeout = new CancellationTokenSource(KillWait, _time);
        try
        {
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning(
                "{Program} or its output didn't end within {Seconds} s of the cancel; QMM stopped waiting for it",
                request.FileName,
                KillWait.TotalSeconds);
        }
    }
}