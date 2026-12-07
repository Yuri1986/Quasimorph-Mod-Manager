using QMM.App.Settings.Models;
using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenBrowsingSettingsSections;

public sealed class ForSections : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task EverySettingIsInExactlyOneSection()
    {
        var window = _fixture.CreateSettingsWindow();

        await Assert.That(window.Sections.Select(section => section.Id))
            .IsEquivalentTo(
                [
                    SettingsSectionId.Game,
                    SettingsSectionId.Downloads,
                    SettingsSectionId.Updates,
                    SettingsSectionId.Appearance,
                    SettingsSectionId.Logging,
                ],
                TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(window.Sections.SelectMany(section => section.Editors.Concat(section.TrailingEditors)).Select(editor => editor.Key))
            .IsEquivalentTo(window.Editors.Select(editor => editor.Key), TUnit.Assertions.Enums.CollectionOrdering.Any);
    }

    [Test]
    public async Task GameIsShownFirst_AndPickingASectionShowsIt()
    {
        var window = _fixture.CreateSettingsWindow();
        await Assert.That(window.SelectedSection!.Id).IsEqualTo(SettingsSectionId.Game);
        await Assert.That(window.ShowsDownloadExtras).IsFalse();

        var downloads = window.Sections.Single(section => section.Id == SettingsSectionId.Downloads);
        downloads.PickCommand.Execute(null);

        await Assert.That(window.SelectedSection).IsSameReferenceAs(downloads);
        await Assert.That(window.Sections.Where(section => section.IsSelected)).IsEquivalentTo([downloads]);
        await Assert.That(window.ShowsDownloadExtras).IsTrue();
    }

    [Test]
    public async Task ASectionWithAnInvalidValueIsMarked()
    {
        var window = _fixture.CreateSettingsWindow();
        var logging = window.Sections.Single(section => section.Id == SettingsSectionId.Logging);
        await Assert.That(logging.HasIssue).IsFalse();

        ((TextSettingViewModel)window.Editors.Single(editor => editor.Key == SettingKey.LogRetentionDays)).Text = "0";

        await Assert.That(logging.HasIssue).IsTrue();
    }

    [Test]
    public async Task AppearanceShowsSwatchesAndJoinedButtons()
    {
        var window = _fixture.CreateSettingsWindow();
        var appearance = window.Sections.Single(section => section.Id == SettingsSectionId.Appearance);

        var accent = (ChoiceSettingViewModel)appearance.Editors[0];
        var theme = (ChoiceSettingViewModel)appearance.Editors[1];
        await Assert.That(accent.Presentation).IsEqualTo(ChoicePresentation.Swatches);
        await Assert.That(accent.Options.All(option => option.Swatch is not null)).IsTrue();
        await Assert.That(theme.Presentation).IsEqualTo(ChoicePresentation.Segmented);
    }

    [Test]
    public async Task AFolderEditorsOpenButtonOpensTheFolder()
    {
        var folder = _fixture.CreateFolder("logs");
        var window = _fixture.CreateSettingsWindow();
        var logFolder = (FolderSettingViewModel)window.Editors.Single(editor => editor.Key == SettingKey.LogFolder);
        logFolder.Text = folder;

        await logFolder.OpenCommand.ExecuteAsync(null);

        await Assert.That(_fixture.Folders.Opened).IsEquivalentTo([folder]);
    }
}