using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Dialogs.Views;
using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Theme.WhenUsingTheDarkTheme;

/// <summary>
/// Spec "Appearance": the setup banner and the message dialog take their colours from the theme, so they stay readable
/// on the dark theme (the banner used to keep a light yellow fill with a white Open settings button).
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldColourBannerAndDialogsFromTheTheme
{
    private readonly HeadlessSession _session;

    public ShouldColourBannerAndDialogsFromTheTheme(HeadlessSession session)
    {
        _session = session;
    }

    private static Color Resource(string key) =>
        Application.Current!.TryFindResource(key, ThemeVariant.Dark, out var value) && value is ISolidColorBrush brush
            ? brush.Color
            : throw new InvalidOperationException($"No brush {key}.");

    private static Color Colour(IBrush? brush) => ((ISolidColorBrush)brush!).Color;

    [Test]
    public async Task TheSetupBanner()
    {
        var (background, text, expectedBackground, expectedText) = await _session.Dispatch(() =>
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
            var viewModel = new MainWindowViewModelBuilder().Build();
            var window = new MainWindow { DataContext = viewModel };
            window.Show();
            viewModel.SetupBanner.Update(["Game data folder"]);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var banner = window.GetVisualDescendants().OfType<SetupBannerView>().Single();
            var result = (
                Colour(banner.GetVisualDescendants().OfType<Border>().First().Background),
                Colour(banner.GetVisualDescendants().OfType<TextBlock>()
                    .Single(block => AutomationProperties.GetAutomationId(block) == "SetupBanner.Text").Foreground),
                Resource("Qmm.WarnBgBrush"),
                Resource("Qmm.TextBrush"));
            window.Close();
            return result;
        });

        await Assert.That(background).IsEqualTo(expectedBackground);
        await Assert.That(text).IsEqualTo(expectedText);
    }

    [Test]
    [Arguments(DialogKind.Error, "!", "Qmm.ErrBrush")]
    [Arguments(DialogKind.Information, "i", "Qmm.InfoBrush")]
    public async Task TheMessageDialogsMark(DialogKind kind, string mark, string key)
    {
        var (actual, expected) = await _session.Dispatch(() =>
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
            var dialog = new MessageDialogViewModel(kind, "Title", "Message", ["Close"]);
            var window = new DialogWindow { Content = new MessageDialogView { DataContext = dialog } };
            window.Show();
            window.UpdateLayout();
            var shown = window.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Text == mark && block.IsVisible);
            var result = (Colour(shown.Foreground), Resource(key));
            window.Close();
            return result;
        });

        await Assert.That(actual).IsEqualTo(expected);
    }
}