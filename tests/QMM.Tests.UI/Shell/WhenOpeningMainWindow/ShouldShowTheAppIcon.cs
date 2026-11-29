using QMM.App.Lifetime.Abstractions;
using QMM.App.Shell.ViewModels;
using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;

namespace QMM.Tests.UI.Shell.WhenOpeningMainWindow;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowTheAppIcon(HeadlessSession session)
{
    [Test]
    public async Task AsTheWindowIcon()
    {
        var hasIcon = await session.Dispatch(() =>
        {
            var window = new MainWindow { DataContext = new MainWindowViewModel(new NoOpLifetime()) };
            var result = window.Icon is not null;
            window.Close();
            return result;
        });

        await Assert.That(hasIcon).IsTrue();
    }

    private sealed class NoOpLifetime : IApplicationLifetimeService
    {
        public void Shutdown(int exitCode = 0)
        {
        }
    }
}