using QMM.App.Shell.ViewModels;

namespace QMM.Tests.Unit.Shell.WhenUpdatingSetupBanner;

public class ForInvalidSettings
{
    [Test]
    public async Task ShowsTheBannerWithTheSpecText()
    {
        var banner = new SetupBannerViewModel();

        banner.Update(["Game data folder", "Mods folder"]);

        await Assert.That(banner.IsVisible).IsTrue();
        await Assert.That(banner.Text).IsEqualTo("Setup incomplete: Game data folder, Mods folder.");
    }

    [Test]
    public async Task AnnouncesTheChangedText()
    {
        var banner = new SetupBannerViewModel();
        var changed = new List<string?>();
        banner.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        banner.Update(["Game folder"]);

        await Assert.That(changed).Contains(nameof(SetupBannerViewModel.IsVisible));
        await Assert.That(changed).Contains(nameof(SetupBannerViewModel.Text));
    }

    [Test]
    public async Task KeepsItsOwnCopyOfTheList()
    {
        var banner = new SetupBannerViewModel();
        var settings = new List<string> { "Game folder" };

        banner.Update(settings);
        settings.Add("Mods folder");

        await Assert.That(banner.Text).IsEqualTo("Setup incomplete: Game folder.");
    }
}