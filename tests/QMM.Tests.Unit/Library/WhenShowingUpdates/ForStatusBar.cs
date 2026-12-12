namespace QMM.Tests.Unit.Library.WhenShowingUpdates;

/// <summary>
/// The status bar shows the running update command's step and how long it has run.
/// </summary>
public class ForStatusBar : LibraryViewModelTestBase
{
    [Test]
    public async Task TheCurrentStep_ShowsInTheStatusBar_WhileACommandRuns()
    {
        Builder.ModUpdateWorkflow.ProgressSteps = ["Downloading 1 Workshop items with SteamCMD"];
        Builder.ModUpdateWorkflow.Gate = new TaskCompletionSource();
        var viewModel = Builder.Build();

        var running = viewModel.StatusBar.ModUpdates.CheckCommand.ExecuteAsync(null);

        await Assert.That(viewModel.StatusBar.ModUpdates.Progress).IsEqualTo("Downloading 1 Workshop items with SteamCMD · 0:00");
        Builder.Time.Advance(TimeSpan.FromSeconds(75));
        await Assert.That(viewModel.StatusBar.ModUpdates.Progress).IsEqualTo("Downloading 1 Workshop items with SteamCMD · 1:15");
        await Assert.That(viewModel.StatusBar.ModUpdates.IsBusy).IsTrue();
        Builder.ModUpdateWorkflow.Gate.SetResult();
        await running;
        await Assert.That(viewModel.StatusBar.ModUpdates.Progress).IsNull();
    }
}