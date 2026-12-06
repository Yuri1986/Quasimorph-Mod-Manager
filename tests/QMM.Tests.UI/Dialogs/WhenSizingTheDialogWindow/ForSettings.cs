using Avalonia;
using Avalonia.Threading;

using QMM.App.Dialogs.Views;
using QMM.App.Settings.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Dialogs.WhenSizingTheDialogWindow;

/// <summary>
/// Issue #77: the Settings window was cut to 640 pixels wide, which hid Save, Cancel and the right half of every setting.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public sealed class ForSettings : IDisposable
{
    private static readonly string[] Footer = ["Settings.Save", "Settings.Cancel", "Settings.RunFirstRunWizard"];

    private readonly SettingsFormFixture _fixture = new();

    private readonly HeadlessSession _session;

    public ForSettings(HeadlessSession session)
    {
        _session = session;
    }

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task OpensAtItsDesignedSizeWithTheButtonsInside()
    {
        var viewModel = _fixture.CreateSettingsWindow();

        var (size, inside) = await _session.Dispatch(() =>
        {
            var window = new DialogWindow { Content = new SettingsWindowView { DataContext = viewModel } };
            window.Show();
            window.UpdateLayout();
            var result = (window.ClientSize, new DialogLayout(window).AreInside([.. Footer, "Setting.GameFolder.Browse"]));
            window.Close();
            return result;
        });

        await Assert.That(size).IsEqualTo(new Size(980, 660));
        await Assert.That(inside).IsTrue();
    }

    [Test]
    public async Task ShrinksToASmallScreenAndKeepsTheButtonsInside()
    {
        var viewModel = _fixture.CreateSettingsWindow();

        var (size, inside) = await _session.Dispatch(() =>
        {
            var window = new DialogWindow { Content = new SettingsWindowView { DataContext = viewModel } };
            window.Show();
            window.FitInto(new Size(800, 500));
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var result = (window.ClientSize, new DialogLayout(window).AreInside(Footer));
            window.Close();
            return result;
        });

        await Assert.That(size).IsEqualTo(new Size(800, 500));
        await Assert.That(inside).IsTrue();
    }
}