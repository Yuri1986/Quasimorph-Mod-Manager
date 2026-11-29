using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Shell.WhenOpeningSettingsFromBanner;

public class ShouldOpenTheSettingsWindow
{
    [Test]
    public async Task WhenTheButtonIsClicked()
    {
        var builder = new MainWindowViewModelBuilder();
        var banner = builder.Build().SetupBanner;

        await Assert.That(banner.OpenSettingsCommand.CanExecute(null)).IsTrue();
        banner.OpenSettingsCommand.Execute(null);

        await Assert.That(builder.SettingsWindow.OpenCount).IsEqualTo(1);
    }
}