using Avalonia;
using Avalonia.Threading;

using QMM.App.Dialogs.Views;
using QMM.App.Setup.Models;
using QMM.App.Setup.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Dialogs.WhenSizingTheDialogWindow;

/// <summary>
/// Issue #78: the first-run wizard was cut to 640 pixels wide, which hid Back, Next and Finish.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public sealed class ForTheFirstRunWizard : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    private readonly HeadlessSession _session;

    public ForTheFirstRunWizard(HeadlessSession session)
    {
        _session = session;
    }

    public void Dispose() => _fixture.Dispose();

    [Test]
    [Arguments(WizardStep.Welcome, "Wizard.Next")]
    [Arguments(WizardStep.Game, "Setting.GameFolder.Browse")]
    [Arguments(WizardStep.Ready, "Wizard.Finish")]
    public async Task OpensAtItsDesignedSizeWithTheButtonsInside(WizardStep step, string automationId)
    {
        var wizard = _fixture.CreateWizard();
        wizard.GoTo(step);

        var (size, inside) = await _session.Dispatch(() =>
        {
            var window = new DialogWindow { Content = new FirstRunWizardView { DataContext = wizard } };
            window.Show();
            window.UpdateLayout();
            var result = (window.ClientSize, new DialogLayout(window).AreInside("Wizard.Skip", "Wizard.Back", automationId));
            window.Close();
            return result;
        });

        await Assert.That(size).IsEqualTo(new Size(880, 640));
        await Assert.That(inside).IsTrue();
    }

    [Test]
    public async Task ShrinksToASmallScreenAndKeepsTheButtonsInside()
    {
        var wizard = _fixture.CreateWizard();
        wizard.GoTo(WizardStep.Game);

        var (size, inside) = await _session.Dispatch(() =>
        {
            var window = new DialogWindow { Content = new FirstRunWizardView { DataContext = wizard } };
            window.Show();
            window.FitInto(new Size(760, 480));
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var result = (window.ClientSize, new DialogLayout(window).AreInside("Wizard.Skip", "Wizard.Back", "Wizard.Next"));
            window.Close();
            return result;
        });

        await Assert.That(size).IsEqualTo(new Size(760, 480));
        await Assert.That(inside).IsTrue();
    }
}