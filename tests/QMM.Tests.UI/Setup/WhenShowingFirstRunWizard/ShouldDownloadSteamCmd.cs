using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

using QMM.App.Setup.Models;
using QMM.App.Setup.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.UI.Setup.WhenShowingFirstRunWizard;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public sealed class ShouldDownloadSteamCmd : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    private readonly HeadlessSession _session;

    public ShouldDownloadSteamCmd(HeadlessSession session)
    {
        _session = session;
    }

    public void Dispose() => _fixture.Dispose();

    private static T Find<T>(Window window, string automationId)
        where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == automationId);

    [Test]
    public async Task AndMarkTheSteamCmdFolderValid()
    {
        var wizard = _fixture.CreateWizard();
        wizard.GoTo(WizardStep.SteamCmd);

        var result = await _session.Dispatch(() =>
        {
            var window = new Window { Content = new FirstRunWizardView { DataContext = wizard } };
            window.Show();
            var statusBefore = Find<TextBlock>(window, "Setting.SteamCmdFolder.Status").Text;
            var download = Find<Button>(window, "SteamCmdDownload.Download");

            download.Command!.Execute(null);
            window.UpdateLayout();
            var after = (
                Find<TextBlock>(window, "Setting.SteamCmdFolder.Status").Text,
                Find<TextBlock>(window, "SteamCmdDownload.Status").Text,
                Find<TextBlock>(window, "SteamCmdDownload.Status").IsVisible,
                Find<TextBlock>(window, "Wizard.SteamCmdTitle").Text);

            window.Close();
            return (statusBefore, after);
        });

        await Assert.That(result.statusBefore).IsEqualTo("✗");
        await Assert.That(result.after.Item1).IsEqualTo("✓");
        await Assert.That(result.after.Item2).StartsWith("SteamCMD is ready in ");
        await Assert.That(result.after.IsVisible).IsTrue();
        await Assert.That(result.after.Item4).IsEqualTo("SteamCMD is ready");
    }
}