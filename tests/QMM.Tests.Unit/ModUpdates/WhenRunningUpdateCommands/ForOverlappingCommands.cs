using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenRunningUpdateCommands;

/// <summary>
/// The update commands of the menu, the rows and the startup check don't overlap: the view model ignores a command
/// while another runs (the workflow itself holds no state).
/// </summary>
public class ForOverlappingCommands
{
    private readonly MainWindowViewModelBuilder _builder = new();

    [Test]
    public async Task ACommandWhileAnotherRuns_IsIgnored()
    {
        var updates = _builder.BuildModUpdates();
        var mod = new LibraryFixture().Mod("1 Mod", "Mod1");
        _builder.ModUpdateWorkflow.Gate = new TaskCompletionSource();

        var running = updates.CheckCommand.ExecuteAsync(null);
        await updates.UpdateAsync(mod);
        await updates.SyncAsync([mod]);
        await updates.CheckOnStartupAsync();
        _builder.ModUpdateWorkflow.Gate.SetResult();
        await running;

        await Assert.That(_builder.ModUpdateWorkflow.Calls).IsEquivalentTo(["Check"]);
    }
}