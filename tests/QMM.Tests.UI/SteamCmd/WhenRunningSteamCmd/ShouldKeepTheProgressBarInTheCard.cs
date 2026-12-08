using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Settings.Models;
using QMM.App.Settings.Views;
using QMM.App.Setup.Models;
using QMM.App.Setup.Views;
using QMM.App.SteamCmd.ViewModels;
using QMM.App.SteamCmd.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.UI.SteamCmd.WhenRunningSteamCmd;

/// <summary>
/// Issue #130: while Download or Check SteamCMD runs, the progress bar sits inside the card and spans its whole width,
/// in the first-run wizard (whose card is narrow) as in the Settings window. Before the fix the bar kept the theme's
/// 200-pixel minimum width in the wizard's narrow text column and stuck out of it. Runs headless on Windows and Linux.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public sealed class ShouldKeepTheProgressBarInTheCard : IDisposable
{
    private const double Tolerance = 0.5;

    private readonly SettingsFormFixture _fixture = new();

    private readonly HeadlessSession _session;

    public ShouldKeepTheProgressBarInTheCard(HeadlessSession session)
    {
        _session = session;
    }

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task InTheFirstRunWizard()
    {
        var wizard = _fixture.CreateWizard();
        wizard.GoTo(WizardStep.SteamCmd);

        var placement = await MeasureWhileCheckingAsync(() => new FirstRunWizardView { DataContext = wizard }, wizard.SteamCmdDownload);

        await AssertSpansTheCard(placement);
    }

    [Test]
    public async Task InTheSettingsWindow()
    {
        var settings = _fixture.CreateSettingsWindow();
        settings.Sections.Single(section => section.Id == SettingsSectionId.Downloads).PickCommand.Execute(null);

        var placement = await MeasureWhileCheckingAsync(() => new SettingsWindowView { DataContext = settings }, settings.SteamCmdDownload);

        await AssertSpansTheCard(placement);
    }

    private static async Task AssertSpansTheCard(BarPlacement placement)
    {
        await Assert.That(placement.Visible).IsTrue();
        await Assert.That(placement.Bar.Left).IsEqualTo(placement.Content.Left).Within(Tolerance);
        await Assert.That(placement.Bar.Right).IsEqualTo(placement.Content.Right).Within(Tolerance);
    }

    // Shows the form, starts Check SteamCMD (held open by the fake's gate), and returns where the bar is and the card's inner area,
    // both in the card's coordinates.
    private async Task<BarPlacement> MeasureWhileCheckingAsync(Func<Control> form, SteamCmdDownloadViewModel download)
    {
        var gate = new TaskCompletionSource();
        _fixture.SteamCmdCheck.Gate = gate;
        return await _session.Dispatch(async () =>
        {
            var window = new Window { Content = form(), SizeToContent = SizeToContent.WidthAndHeight };
            window.Show();
            var check = download.CheckCommand.ExecuteAsync(null);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var view = window.GetVisualDescendants().OfType<SteamCmdDownloadView>().Single();
            var card = view.GetVisualDescendants().OfType<Border>().First();
            var bar = view.GetVisualDescendants().OfType<ProgressBar>()
                .Single(control => AutomationProperties.GetAutomationId(control) == "SteamCmdDownload.Progress");
            var topLeft = bar.TranslatePoint(default, card)
                ?? throw new InvalidOperationException("The bar isn't in the card.");
            var inset = card.Padding + card.BorderThickness;
            var placement = new BarPlacement(
                bar.IsEffectivelyVisible,
                new Rect(topLeft, bar.Bounds.Size),
                new Rect(card.Bounds.Size).Deflate(inset));

            gate.SetResult();
            await check;
            window.Close();
            return placement;
        });
    }

    private sealed record BarPlacement(bool Visible, Rect Bar, Rect Content);
}
