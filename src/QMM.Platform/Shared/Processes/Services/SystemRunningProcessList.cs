using System.Diagnostics;

using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.Shared.Processes.Services;

/// <summary>
/// <see cref="IRunningProcessList" /> on top of <see cref="Process.GetProcesses()" />. The same code works on every OS.
/// </summary>
public sealed class SystemRunningProcessList : IRunningProcessList
{
    /// <inheritdoc />
    public IReadOnlyList<RunningProcessInfo> GetProcesses()
    {
        var result = new List<RunningProcessInfo>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    result.Add(new RunningProcessInfo(process.Id, process.ProcessName));
                }
                catch (InvalidOperationException)
                {
                    // It exited while the list was read.
                }
            }
        }

        return result;
    }
}