using System.IO.Abstractions.TestingHelpers;

using NSubstitute;

using QMM.Core.GameProcess.Abstractions;
using QMM.Core.GameProcess.Services;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;
using QMM.Platform.Linux.GameProcess.Services;
using QMM.Platform.Windows.GameProcess.Services;

namespace QMM.Tests.Unit.GameProcess.WhenDetectingGame;

/// <summary>
/// Listing the processes blocks, so the detectors do it off the caller's (UI) thread: the call returns while the
/// list is still being read.
/// </summary>
public sealed class ShouldNotBlockTheCaller : IDisposable
{
    private static readonly string[] DefaultNames = ["Quasimorph.exe", "Quasimorph"];

    private readonly ManualResetEventSlim _gate = new();
    private readonly IRunningProcessList _processes = Substitute.For<IRunningProcessList>();

    public ShouldNotBlockTheCaller()
    {
        _processes.GetProcesses().Returns(_ =>
        {
            _gate.Wait(TimeSpan.FromSeconds(10));
            return [new RunningProcessInfo(42, "Quasimorph")];
        });
    }

    public void Dispose() => _gate.Dispose();

    [Test]
    public Task OnWindows() => AssertNotBlockingAsync(new WindowsGameProcessDetector(_processes, new GameProcessMatcher()));

    [Test]
    public Task OnLinux() =>
        AssertNotBlockingAsync(new LinuxGameProcessDetector(_processes, new GameProcessMatcher(), new MockFileSystem()));

    private async Task AssertNotBlockingAsync(IGameProcessDetector detector)
    {
        var finding = detector.FindRunningGameAsync(DefaultNames, CancellationToken.None);
        var completedWhenReturned = finding.IsCompleted;
        _gate.Set();
        var game = await finding;

        await Assert.That(completedWhenReturned).IsFalse();
        await Assert.That(game?.Id).IsEqualTo(42);
    }
}