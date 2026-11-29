using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Tests.Common.Processes.Services;

/// <summary>
/// <see cref="IRunningProcessList" /> that returns the processes a test adds.
/// </summary>
public sealed class FakeRunningProcessList : IRunningProcessList
{
    private readonly List<RunningProcessInfo> _processes = [];

    /// <summary>
    /// Adds a running process.
    /// </summary>
    public FakeRunningProcessList With(int id, string name)
    {
        _processes.Add(new RunningProcessInfo(id, name));
        return this;
    }

    /// <inheritdoc />
    public IReadOnlyList<RunningProcessInfo> GetProcesses() => [.. _processes];
}