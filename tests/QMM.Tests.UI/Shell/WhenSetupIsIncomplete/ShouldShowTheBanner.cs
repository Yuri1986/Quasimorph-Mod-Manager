using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Shell.WhenSetupIsIncomplete;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowTheBanner
{
    private readonly HeadlessSession _session;

    public ShouldShowTheBanner(HeadlessSession session)
    {
        _session = session;
    }

    private static T Find<T>(Window window, string automationId)
        where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == automationId);

    [Test]
    public async Task WithTheInvalidSettings()
    {
        var (visibleBefore, visibleAfter, text) = await _session.Dispatch(() =>
        {
            var viewModel = new MainWindowViewModelBuilder().Build();
            var window = new MainWindow { DataContext = viewModel };
            window.Show();
            var banner = Find<SetupBannerView>(window, "SetupBanner");
            var before = banner.IsVisible;

            viewModel.SetupBanner.Update(["Game data folder"]);
            window.UpdateLayout();
            var result = (before, banner.IsVisible, Find<TextBlock>(window, "SetupBanner.Text").Text);

            window.Close();
            return result;
        });

        await Assert.That(visibleBefore).IsFalse();
        await Assert.That(visibleAfter).IsTrue();
        await Assert.That(text).IsEqualTo("Setup incomplete: Game data folder.");
    }
}