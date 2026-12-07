using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.UI.Theme.WhenShowingAWarningFill;

/// <summary>
/// Spec "Appearance": text on a warning fill uses <c>Qmm.OnWarnBrush</c>, which reads well on each variant's warning
/// colour whatever the accent (the log's problem badge used the accent's text colour).
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldUseTheOnWarnText
{
    private readonly HeadlessSession _session;

    public ShouldUseTheOnWarnText(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    [Arguments("Dark")]
    [Arguments("Light")]
    public async Task OnWarn_HasReadableContrastOnWarn(string variantName)
    {
        var variant = variantName == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var (text, fill) = await _session.Dispatch(() => (Resource("Qmm.OnWarnBrush", variant), Resource("Qmm.WarnBrush", variant)));

        // WCAG AA for normal text.
        await Assert.That(Contrast(text, fill)).IsGreaterThanOrEqualTo(4.5);
    }

    [Test]
    public async Task TheLogsProblemBadge()
    {
        var (foreground, expected) = await _session.Dispatch(() =>
        {
            var viewModel = new MainWindowViewModelBuilder().Build();
            var window = new MainWindow { DataContext = viewModel };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var count = window.GetVisualDescendants().OfType<TextBlock>()
                .Single(block => AutomationProperties.GetAutomationId(block) == "StatusBar.Log.ProblemCount");
            var result = (((ISolidColorBrush)count.Foreground!).Color, Resource("Qmm.OnWarnBrush", window.ActualThemeVariant));
            window.Close();
            return result;
        });

        await Assert.That(foreground).IsEqualTo(expected);
    }

    private static Color Resource(string key, ThemeVariant variant) =>
        Application.Current!.TryFindResource(key, variant, out var value) && value is ISolidColorBrush brush
            ? brush.Color
            : throw new InvalidOperationException($"No brush {key}.");

    private static double Contrast(Color first, Color second)
    {
        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(Color colour) =>
        (0.2126 * Channel(colour.R)) + (0.7152 * Channel(colour.G)) + (0.0722 * Channel(colour.B));

    private static double Channel(byte value)
    {
        var c = value / 255.0;
        return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }
}