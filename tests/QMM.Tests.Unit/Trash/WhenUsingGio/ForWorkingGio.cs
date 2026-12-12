using QMM.Core.Processes.Models;
using QMM.Platform.Linux.Trash.Services;
using QMM.Tests.Common.Processes.Services;

namespace QMM.Tests.Unit.Trash.WhenUsingGio;

public class ForWorkingGio
{
    private const string ModPath = "/games/mods/Mod";

    [Test]
    public async Task RunsGioTrash_WithThePathAfterDoubleDash()
    {
        var runner = new ScriptedProcessRunner().Enqueue(0);

        await new GioTrash(runner).MoveToTrashAsync(ModPath, CancellationToken.None);

        await Assert.That(runner.Requests[0]).IsEquivalentTo(new ProcessRequest("gio", ["trash", "--", ModPath]));
    }
}