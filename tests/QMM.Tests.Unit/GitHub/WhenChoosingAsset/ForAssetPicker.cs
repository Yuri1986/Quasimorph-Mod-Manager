using QMM.App.GitHub.ViewModels;
using QMM.Tests.Common.GitHub.Services;

namespace QMM.Tests.Unit.GitHub.WhenChoosingAsset;

public class ForAssetPicker
{
    private readonly AssetPickerViewModel _picker;

    public ForAssetPicker()
    {
        var release = new GitHubReleaseBuilder().Tag("v1.0").Assets("Mod-1.0.zip", "Mod-1.0.tar.gz").Build();
        _picker = new AssetPickerViewModel("o/r", release, release.Assets);
    }

    [Test]
    public async Task ItListsTheArchives_AndSaysTheChoiceIsRemembered()
    {
        await Assert.That(_picker.Assets.Count).IsEqualTo(2);
        await Assert.That(_picker.Message).Contains("v1.0 of o/r has 2 archives");
        await Assert.That(_picker.Message).Contains("remembers");
    }

    [Test]
    public async Task Install_NeedsAPick_AndClosesWithIt()
    {
        await Assert.That(_picker.ChooseCommand.CanExecute(null)).IsFalse();
        _picker.SelectedAsset = _picker.Assets[1];

        _picker.ChooseCommand.Execute(null);

        await Assert.That(_picker.Result!.Name).IsEqualTo("Mod-1.0.tar.gz");
    }

    [Test]
    public async Task Cancel_ClosesWithNothing()
    {
        _picker.SelectedAsset = _picker.Assets[0];

        _picker.CancelCommand.Execute(null);

        await Assert.That(_picker.Result).IsNull();
    }
}