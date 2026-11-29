using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Shell.WhenOpeningMainWindow;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowTheAppIcon(HeadlessSession session)
{
    [Test]
    public async Task AsTheWindowIcon()
    {
        var hasIcon = await session.Dispatch(() =>
        {
            var window = new MainWindow { DataContext = new MainWindowViewModelBuilder().Build() };
            var result = window.Icon is not null;
            window.Close();
            return result;
        });

        await Assert.That(hasIcon).IsTrue();
    }
}