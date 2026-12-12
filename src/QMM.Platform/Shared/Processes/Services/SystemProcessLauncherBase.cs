using System.ComponentModel;
using System.Diagnostics;

using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.Shared.Processes.Services;

/// <summary>
/// The start code <see cref="SystemProcessRunner" /> and <see cref="SystemProcessStarter" /> share: the same argument
/// list, working folder and environment handling, and the same <see cref="ProcessStartException" /> for a failed
/// start.
/// </summary>
public abstract class SystemProcessLauncherBase
{
    /// <summary>
    /// Starts <paramref name="request" /> with standard input, output and error redirected to QMM. The caller owns (and
    /// disposes) the returned process.
    /// </summary>
    /// <param name="request">What to start.</param>
    /// <exception cref="ProcessStartException">The process couldn't be started.</exception>
    protected static Process StartWithRedirectedStreams(ProcessRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var startInfo = CreateStartInfo(request);
        startInfo.RedirectStandardInput = true;
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;
        if (request.OutputEncoding is { } encoding)
        {
            startInfo.StandardOutputEncoding = encoding;
            startInfo.StandardErrorEncoding = encoding;
        }

        return Start(request, startInfo);
    }

    /// <summary>
    /// Starts <paramref name="request" /> without redirected streams, so the child inherits nothing it has to keep open
    /// for QMM. The caller owns (and disposes) the returned process.
    /// </summary>
    /// <param name="request">What to start.</param>
    /// <exception cref="ProcessStartException">The process couldn't be started.</exception>
    protected static Process StartWithoutRedirection(ProcessRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Start(request, CreateStartInfo(request));
    }

    private static Process Start(ProcessRequest request, ProcessStartInfo startInfo)
    {
        var process = new Process { StartInfo = startInfo };
        try
        {
            // The real start behind IProcessRunner and IProcessStarter (BannedSymbols.txt, ADR 0019).
#pragma warning disable RS0030
            process.Start();
#pragma warning restore RS0030
            return process;
        }
        catch (Win32Exception exception)
        {
            process.Dispose();
            throw new ProcessStartException($"Couldn't start {request.FileName}: {exception.Message}", exception);
        }
    }

    private static ProcessStartInfo CreateStartInfo(ProcessRequest request)
    {
        var startInfo = new ProcessStartInfo(request.FileName)
        {
            UseShellExecute = false,
            // No console window for console programs (a launch command such as cmd). GUI programs (the game, explorer,
            // an uninstaller) ignore it and show their windows as usual.
            CreateNoWindow = true,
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
}