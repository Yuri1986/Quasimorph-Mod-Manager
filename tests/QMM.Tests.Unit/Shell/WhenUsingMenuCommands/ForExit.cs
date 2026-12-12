using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Shell.WhenUsingMenuCommands;

public class ForExit
{
    [Test]
    public async Task ShutsTheAppDownWithExitCodeZero()
    {
        var builder = new MainWindowViewModelBuilder();
        var viewModel = builder.Build();

        viewModel.TopBar.FileMenu.ExitCommand.Execute(null);

        await Assert.That(builder.Lifetime.ShutdownCalls).IsEquivalentTo([0]);
    }
}