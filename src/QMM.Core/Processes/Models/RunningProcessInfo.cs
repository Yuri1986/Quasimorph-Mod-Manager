namespace QMM.Core.Processes.Models;

/// <summary>
/// A process running on this machine.
/// </summary>
/// <param name="Id">The OS process id.</param>
/// <param name="Name">The process name as the OS reports it, without <c>.exe</c> on Windows.</param>
public sealed record RunningProcessInfo(int Id, string Name);