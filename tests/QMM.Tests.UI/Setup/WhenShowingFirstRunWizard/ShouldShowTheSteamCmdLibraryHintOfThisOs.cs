using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

using Microsoft.Extensions.DependencyInjection;

using QMM.App.Setup.Models;
using QMM.App.Setup.Views;
using QMM.Core.SteamCmd.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.UI.Setup.WhenShowingFirstRunWizard;

// The SteamCMD step shows the platform's missing-library hint, the same text a failed start shows (review PA-C8).
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public sealed class ShouldShowTheSteamCmdLibraryHintOfThisOs : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    private readonly HeadlessSession _session;

    public ShouldShowTheSteamCmdLibraryHintOfThisOs(HeadlessSession session)
    {
        _session = session;
    }

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task WhenTheOsHasOne()
    {
        var (isVisible, text) = await ShowHintAsync();

        await Assert.That(isVisible).IsTrue();
        await Assert.That(text).IsEqualTo("Install the 32-bit libraries.");
    }

    [Test]
    public async Task AndNoneWhenTheOsHasNone()
    {
        _fixture.ConfigureServices = services =>
            services.AddSingleton(new SteamCmdPlatform("steamcmd.exe", new Uri("https://steamcmd.invalid/steamcmd.zip"), null));

        var (isVisible, _) = await ShowHintAsync();

        await Assert.That(isVisible).IsFalse();
    }

    private Task<(bool isVisible, string? text)> ShowHintAsync()
    {
        var wizard = _fixture.CreateWizard();
        wizard.GoTo(WizardStep.SteamCmd);

        return _session.Dispatch(() =>
        {
            var window = new Window { Content = new FirstRunWizardView { DataContext = wizard } };
            window.Show();
            var hint = window.GetVisualDescendants()
                .OfType<TextBlock>()
                .Single(c => AutomationProperties.GetAutomationId(c) == "Wizard.SteamCmdLibraryHint");
            var result = (hint.IsVisible, hint.Text);
            window.Close();
            return result;
        });
    }
}