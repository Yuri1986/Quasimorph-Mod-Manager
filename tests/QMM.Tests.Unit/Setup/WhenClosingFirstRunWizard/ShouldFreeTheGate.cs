using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Setup.Services;
using QMM.App.Theme.Abstractions;
using QMM.App.Threading.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Setup.Services;

namespace QMM.Tests.Unit.Setup.WhenClosingFirstRunWizard;

public sealed class ShouldFreeTheGate : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();
    private readonly ExclusiveGate _gate = new();

    public void Dispose() => _fixture.Dispose();

    private FirstRunWizardOpener CreateOpener(IDialogService dialogs, IAppearanceSync appearance) =>
        new(_fixture.CreateWizard, dialogs, appearance, new RecordingWizardFollowUp(), _gate, NullLogger<FirstRunWizardOpener>.Instance);

    [Test]
    public async Task AfterShowingTheWizardThrows()
    {
        var dialogs = Substitute.For<IDialogService>();
        dialogs.ShowDialogAsync(Arg.Any<DialogViewModel<bool>>()).ThrowsAsync(new InvalidOperationException("no window"));
        var opener = CreateOpener(dialogs, _fixture.Appearance);

        await Assert.That(opener.OpenAsync).Throws<InvalidOperationException>();

        using var again = _gate.TryEnter();
        await Assert.That(again).IsNotNull();
    }

    [Test]
    public async Task AfterEndingThePreviewThrows()
    {
        var appearance = Substitute.For<IAppearanceSync>();
        appearance.When(a => a.EndPreview()).Do(_ => throw new InvalidOperationException("clean-up failed"));
        var opener = CreateOpener(_fixture.Dialogs, appearance);

        await Assert.That(opener.OpenAsync).Throws<InvalidOperationException>();

        using var again = _gate.TryEnter();
        await Assert.That(again).IsNotNull();
    }
}