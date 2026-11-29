using NSubstitute;

using QMM.App.Settings.Services;
using QMM.Core.AppData.Abstractions;
using QMM.Tests.Common.Dialogs.Services;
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

    [Test]
    public async Task UntilF08_ThePlaceholderNamesTheSettingsFile()
    {
        var dialogs = new RecordingDialogService();
        var paths = Substitute.For<IAppDataPaths>();
        paths.SettingsFile.Returns(Path.Combine("app-data", "settings.json"));

        await new PlaceholderSettingsWindowOpener(dialogs, paths).OpenAsync();

        await Assert.That(dialogs.Shown.Single().Message!).Contains(Path.Combine("app-data", "settings.json"));
    }
}