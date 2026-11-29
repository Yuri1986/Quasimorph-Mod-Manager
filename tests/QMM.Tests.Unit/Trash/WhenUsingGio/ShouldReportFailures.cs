using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Core.Trash.Exceptions;
using QMM.Platform.Linux.Trash.Services;
using QMM.Tests.Common.Processes.Services;

namespace QMM.Tests.Unit.Trash.WhenUsingGio;

public class ShouldReportFailures
{
    private const string ModPath = "/games/mods/Mod";

    [Test]
    public async Task RunsGioTrash_WithThePathAfterDoubleDash()
    {
        var runner = new ScriptedProcessRunner().Enqueue(0);

        await new GioTrash(runner).MoveToTrashAsync(ModPath, CancellationToken.None);

        await Assert.That(runner.Requests[0]).IsEquivalentTo(new ProcessRequest("gio", ["trash", "--", ModPath]));
    }

    [Test]
    public async Task ForNonZeroExitCode_WithGiosMessage()
    {
        var runner = new ScriptedProcessRunner().Enqueue(
            2,
            new ProcessOutputLine(ProcessOutputStream.StandardError, "gio: Unable to find or create trash directory"));

        var exception = await Assert.That(() => new GioTrash(runner).MoveToTrashAsync(ModPath, CancellationToken.None))
            .Throws<SystemTrashException>();

        await Assert.That(exception!.Message).Contains("Unable to find or create trash directory");
    }

    [Test]
    public async Task ForMissingGio()
    {
        var runner = new ScriptedProcessRunner().EnqueueFailure(new ProcessStartException("No such file"));

        await Assert.That(() => new GioTrash(runner).MoveToTrashAsync(ModPath, CancellationToken.None))
            .Throws<SystemTrashException>();
    }
}