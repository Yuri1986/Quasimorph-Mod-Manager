using Microsoft.Extensions.DependencyInjection;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Settings.Models;
using QMM.App.Settings.Services;
using QMM.App.Settings.ViewModels;
using QMM.App.Threading.Abstractions;
using QMM.App.Threading.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Setup.Services;

namespace QMM.Tests.Unit.Settings.WhenOpeningSettingsWindow;

public sealed class ShouldFreeTheGate : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();
    private readonly ExclusiveGate _gate = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task AfterShowingTheWindowThrows()
    {
        var dialogs = Substitute.For<IDialogService>();
        dialogs.ShowDialogAsync(Arg.Any<DialogViewModel<SettingsWindowResult>>())
            .ThrowsAsync(new InvalidOperationException("no window"));
        var opener = new SettingsWindowOpener(_fixture.CreateSettingsWindow, dialogs, new RecordingWizardOpener(), _gate);

        await Assert.That(opener.OpenAsync).Throws<InvalidOperationException>();

        using var again = _gate.TryEnter();
        await Assert.That(again).IsNotNull();
    }

    [Test]
    public async Task AfterTheCleanUpThrows()
    {
        var closed = false;
        var debouncer = Substitute.For<IDebouncer>();
        debouncer.When(d => d.Cancel()).Do(_ =>
        {
            if (closed)
            {
                throw new InvalidOperationException("clean-up failed");
            }
        });
        _fixture.ConfigureServices = services => services.AddSingleton(debouncer);
        _fixture.Dialogs.AnswerDialog<SettingsWindowViewModel>(_ =>
        {
            closed = true;
            return SettingsWindowResult.Closed;
        });
        var opener = new SettingsWindowOpener(_fixture.CreateSettingsWindow, _fixture.Dialogs, new RecordingWizardOpener(), _gate);

        await Assert.That(opener.OpenAsync).Throws<InvalidOperationException>();

        using var again = _gate.TryEnter();
        await Assert.That(again).IsNotNull();
    }
}