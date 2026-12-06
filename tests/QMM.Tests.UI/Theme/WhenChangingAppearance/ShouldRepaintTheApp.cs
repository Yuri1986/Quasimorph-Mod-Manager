using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

using QMM.App.Theme.Services;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Headless.Services;

namespace QMM.Tests.UI.Theme.WhenChangingAppearance;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldRepaintTheApp
{
    private readonly AccentPalette _palette = new();

    private readonly HeadlessSession _session;

    public ShouldRepaintTheApp(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task DarkTheme_SwitchesTheVariantAndTheBackground()
    {
        var (variant, background) = await _session.Dispatch(() =>
        {
            var appearance = new AvaloniaAppearance();
            try
            {
                appearance.Apply(ThemeSetting.Dark, _palette.Get(AccentSetting.Orange));
                return (Application.Current!.ActualThemeVariant, BrushColour(new Window(), "Qmm.BgBrush"));
            }
            finally
            {
                appearance.Apply(ThemeSetting.System, _palette.Get(AccentSetting.Orange));
            }
        });

        await Assert.That(variant).IsEqualTo(ThemeVariant.Dark);
        await Assert.That(background).IsEqualTo(Color.Parse("#0F1113"));
    }

    [Test]
    public async Task NewAccent_RecoloursAShownControl()
    {
        var (before, after) = await _session.Dispatch(() =>
        {
            var appearance = new AvaloniaAppearance();
            var border = new Border { Width = 10, Height = 10 };
            border.Bind(Border.BackgroundProperty, border.GetResourceObservable("Qmm.AccentBrush"));
            var window = new Window { Content = border };
            window.Show();
            try
            {
                appearance.Apply(ThemeSetting.Light, _palette.Get(AccentSetting.Orange));
                Dispatcher.UIThread.RunJobs();
                var first = ((ISolidColorBrush)border.Background!).Color;
                appearance.Apply(ThemeSetting.Light, _palette.Get(AccentSetting.Teal));
                Dispatcher.UIThread.RunJobs();
                return (first, ((ISolidColorBrush)border.Background!).Color);
            }
            finally
            {
                appearance.Apply(ThemeSetting.System, _palette.Get(AccentSetting.Orange));
                window.Close();
            }
        });

        await Assert.That(before).IsEqualTo(Color.Parse("#B04E16"));
        await Assert.That(after).IsEqualTo(Color.Parse("#0E7A6D"));
    }

    private static Color BrushColour(Window window, string key) =>
        window.TryFindResource(key, Application.Current!.ActualThemeVariant, out var value) && value is ISolidColorBrush brush
            ? brush.Color
            : default;
}