using QMM.Core.Processes.Models;
using QMM.Core.Trash.Exceptions;
using QMM.Platform.MacOS.Trash.Services;
using QMM.Tests.Common.Processes.Services;

namespace QMM.Tests.Unit.Trash.WhenUsingFinder;

public class ShouldPassThePathAsAnArgument
{
    [Test]
    public async Task NotInsideTheScript()
    {
        const string path = "/Users/player/mods/Mod \"quoted\"";
        var runner = new ScriptedProcessRunner().Enqueue(0);

        await new FinderTrash(runner).MoveToTrashAsync(path, CancellationToken.None);

        var request = runner.Requests[0];
        await Assert.That(request.FileName).IsEqualTo("osascript");
        await Assert.That(request.Arguments[^1]).IsEqualTo(path);
        await Assert.That(request.Arguments.Take(request.Arguments.Count - 1).Any(a => a.Contains("quoted", StringComparison.Ordinal)))
            .IsFalse();
    }

    [Test]
    public async Task AndThrowSystemTrash_WhenFinderRefuses()
    {
        var runner = new ScriptedProcessRunner().Enqueue(
            1,
            new ProcessOutputLine(ProcessOutputStream.StandardError, "Not authorized to send Apple events to Finder."));

        var exception = await Assert.That(() => new FinderTrash(runner).MoveToTrashAsync("/tmp/x", CancellationToken.None))
            .Throws<SystemTrashException>();

        await Assert.That(exception!.Message).Contains("Not authorized");
    }
}