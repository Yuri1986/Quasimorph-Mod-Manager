using QMM.App.Shell.ViewModels;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Shell.WhenUpdatingSetupBanner;

public class ForNoInvalidSettings
{
    [Test]
    public async Task IsHiddenAtStart()
    {
        var banner = new SetupBannerViewModel(new RecordingSettingsWindowOpener());

        await Assert.That(banner.IsVisible).IsFalse();
        await Assert.That(banner.Text).IsEmpty();
    }

    [Test]
    public async Task HidesTheBannerAgain()
    {
        var banner = new SetupBannerViewModel(new RecordingSettingsWindowOpener());
        banner.Update(["Game folder"]);

        banner.Update([]);

        await Assert.That(banner.IsVisible).IsFalse();
    }
}