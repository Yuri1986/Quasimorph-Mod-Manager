using QMM.Core.Processes.Models;

namespace QMM.Core.Processes.Abstractions;

/// <summary>
/// Lists the processes running on this machine.
/// </summary>
public interface IRunningProcessList
{
    /// <summary>
    /// Returns a snapshot of the running processes. Processes that exit while the list is read are left out.
    /// </summary>
    IReadOnlyList<RunningProcessInfo> GetProcesses();
}