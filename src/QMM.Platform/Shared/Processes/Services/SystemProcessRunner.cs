using System.ComponentModel;
using System.Diagnostics;

using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.Shared.Processes.Services;

/// <summary>
/// <see cref="IProcessRunner" /> on top of <see cref="Process" />. The same code works on every OS.
/// </summary>
public sealed class SystemProcessRunner : IProcessRunner
{
    /// <inheritdoc />
    public async Task<int> RunAsync(
        ProcessRequest request,
        Action<ProcessOutputLine>? onOutput,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        using var process = new Process { StartInfo = CreateStartInfo(request) };
        var outputLock = new Lock();
        process.OutputDataReceived += (_, e) => Forward(ProcessOutputStream.StandardOutput, e.Data);
        process.ErrorDataReceived += (_, e) => Forward(ProcessOutputStream.StandardError, e.Data);

        try
        {
            process.Start();
        }
        catch (Win32Exception exception)
        {
            throw new ProcessStartException($"Couldn't start {request.FileName}: {exception.Message}", exception);
        }

        // Programs that wait for input see end-of-file instead of hanging.
        process.StandardInput.Close();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            // Also waits until both redirected streams have been read to the end.
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            Kill(process);
            await process.WaitForExitAsync(CancellationToken.None);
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

    private static ProcessStartInfo CreateStartInfo(ProcessRequest request)
    {
        var startInfo = new ProcessStartInfo(request.FileName)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = request.WorkingDirectory ?? string.Empty,
        };
        foreach (var argument in request.Arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        foreach (var (name, value) in request.EnvironmentOverrides ?? new Dictionary<string, string?>())
        {
            if (value is null)
            {
                startInfo.Environment.Remove(name);
            }
            else
            {
                startInfo.Environment[name] = value;
            }
        }

        return startInfo;
    }

    private static void Kill(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // It exited on its own in the meantime.
        }
    }
}