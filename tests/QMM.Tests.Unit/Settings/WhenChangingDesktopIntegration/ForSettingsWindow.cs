using CommunityToolkit.Mvvm.Input;

using QMM.App.Settings.Models;
using QMM.Core.DesktopIntegration.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenChangingDesktopIntegration;

public sealed class ForSettingsWindow : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task WhereAvailable_TheDesktopSectionComesBeforeLogging()
    {
        _fixture.Desktop.IsAvailable = true;

        var window = _fixture.CreateSettingsWindow();

        await Assert.That(window.Sections.Select(section => section.Id))
            .IsEquivalentTo(
                [
                    SettingsSectionId.Game,
                    SettingsSectionId.Downloads,
                    SettingsSectionId.Updates,
                    SettingsSectionId.Appearance,
                    SettingsSectionId.Desktop,
                    SettingsSectionId.Logging,
                ],
                TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task PickingTheDesktopSectionShowsTheSwitches()
    {
        _fixture.Desktop.IsAvailable = true;
        var window = _fixture.CreateSettingsWindow();

        window.Sections.Single(section => section.Id == SettingsSectionId.Desktop).PickCommand.Execute(null);

        await Assert.That(window.ShowsDesktopExtras).IsTrue();
        await Assert.That(window.ShowsDownloadExtras).IsFalse();
    }

    [Test]
    public async Task ASwitchCountsAsAChange_AndSaveAppliesIt()
    {
        _fixture.Desktop.IsAvailable = true;
        var window = _fixture.CreateSettingsWindow();

        window.DesktopIntegration.DesktopShortcut = true;
        await Assert.That(window.ChangeCount).IsEqualTo(1);
        await ((IAsyncRelayCommand)window.SaveCommand).ExecuteAsync(null);

        await Assert.That(_fixture.Desktop.Applied).IsEquivalentTo([new DesktopIntegrationState(false, true)]);
        await Assert.That(window.Result).IsEqualTo(SettingsWindowResult.Saved);
    }

    [Test]
    public async Task WhenApplyingFails_TheErrorIsShown_AndTheWindowClosesAsSaved()
    {
        _fixture.Desktop.IsAvailable = true;
        _fixture.Desktop.Failure = new UnauthorizedAccessException("Access denied.");
        var window = _fixture.CreateSettingsWindow();
        var closed = false;
        window.CloseRequested += (_, _) => closed = true;
        window.DesktopIntegration.MenuEntry = true;

        await ((IAsyncRelayCommand)window.SaveCommand).ExecuteAsync(null);

        await Assert.That(closed).IsTrue();
        await Assert.That(window.Result).IsEqualTo(SettingsWindowResult.Saved);
        await Assert.That(_fixture.Dialogs.Shown.Single().Title).IsEqualTo("Can't change the desktop entries");
    }

    [Test]
    public async Task ASwitchAlone_ShowsSaveInTheAccentColour()
    {
        _fixture.Desktop.IsAvailable = true;
        var window = _fixture.CreateSettingsWindow();
        await Assert.That(window.HasUnsavedChanges).IsFalse();

        window.DesktopIntegration.DesktopShortcut = true;

        await Assert.That(window.Editors.Any(editor => editor.IsChanged)).IsFalse();
        await Assert.That(window.HasUnsavedChanges).IsTrue();
        await Assert.That(window.SaveText).IsEqualTo("Save (1)");
    }
}