using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.ModUpdates.ViewModels;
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

    [Test]
    public async Task ACommandWhileAnotherRuns_IsLoggedAsIgnored()
    {
        var logger = new FakeLogger<ModUpdatesViewModel>();
        var updates = _builder.BuildModUpdates(logger);
        _builder.ModUpdateWorkflow.Gate = new TaskCompletionSource();

        var running = updates.CheckCommand.ExecuteAsync(null);
        await updates.CheckOnStartupAsync();
        _builder.ModUpdateWorkflow.Gate.SetResult();
        await running;

        await Assert.That(logger.Collector.GetSnapshot().Select(entry => (entry.Level, entry.Message)))
            .Contains((LogLevel.Information, "A mod update command is already running; the new one was ignored"));
    }
}