using NSubstitute;

using QMM.App.Settings.Models;
using QMM.App.Settings.Services;
using QMM.App.Settings.ViewModels;
using QMM.App.Setup.Abstractions;
using QMM.App.Threading.Services;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenClosingSettingsWindow;

/// <summary>
/// The opener disposes the closed window's view model, which removes its handlers from the editors (review PA-D2).
/// </summary>
public sealed class ShouldStopListeningToItsEditors : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task OnceTheOpenerHasClosedIt()
    {
        SettingsWindowViewModel? shown = null;
        _fixture.Dialogs.AnswerDialog<SettingsWindowViewModel>(window =>
        {
            shown = window;
            return SettingsWindowResult.Closed;
        });
        var opener = new SettingsWindowOpener(
            _fixture.CreateSettingsWindow,
            _fixture.Dialogs,
            Substitute.For<IFirstRunWizardOpener>(),
            new ExclusiveGate());

        await opener.OpenAsync();
        var changes = new List<string?>();
        shown!.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        ((TextSettingViewModel)shown.Editors.Single(e => e.Key == SettingKey.LogRetentionDays)).Text = "30";

        await Assert.That(changes).DoesNotContain(nameof(SettingsWindowViewModel.ChangeCount));
    }

    [Test]
    public async Task WhileItIsOpen()
    {
        var window = _fixture.CreateSettingsWindow();
        var changes = new List<string?>();
        window.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        ((TextSettingViewModel)window.Editors.Single(e => e.Key == SettingKey.LogRetentionDays)).Text = "30";

        await Assert.That(changes).Contains(nameof(SettingsWindowViewModel.ChangeCount));
    }
}