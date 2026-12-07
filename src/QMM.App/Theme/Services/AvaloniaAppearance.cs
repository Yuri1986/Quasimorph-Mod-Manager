using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

using QMM.App.Theme.Abstractions;
using QMM.App.Theme.Models;
using QMM.App.Theme.Views;
using QMM.Core.Settings.Models;

namespace QMM.App.Theme.Services;

/// <summary>
/// <see cref="IAppearance" /> for the current Avalonia application: sets its requested theme variant, recolours the
/// <c>Qmm.Accent*</c> brushes of <see cref="QmmTheme" /> on both variants, and sets Fluent's accent, so the built-in
/// controls (check boxes, focus rings, selection) follow too.
/// </summary>
public sealed class AvaloniaAppearance : IAppearance
{
    // The selection background is the accent at this opacity (0.18 on dark, 0.12 on light).
    private const byte DarkSelectionAlpha = 46;
    private const byte LightSelectionAlpha = 31;

    /// <inheritdoc />
    public void Apply(ThemeSetting theme, AccentPair accent)
    {
        ArgumentNullException.ThrowIfNull(accent);

        if (Application.Current is not { } app)
        {
            return;
        }

        app.RequestedThemeVariant = theme switch
        {
            ThemeSetting.Dark => ThemeVariant.Dark,
            ThemeSetting.Light => ThemeVariant.Light,
            _ => ThemeVariant.Default,
        };
        foreach (var qmm in app.Styles.OfType<QmmTheme>())
        {
            Paint(qmm, ThemeVariant.Dark, accent.Dark, DarkSelectionAlpha);
            Paint(qmm, ThemeVariant.Light, accent.Light, LightSelectionAlpha);
        }
    }

    private static void Paint(QmmTheme qmm, ThemeVariant variant, AccentColours colours, byte selectionAlpha)
    {
        SetColour(qmm, variant, "Qmm.AccentBrush", colours.Fill);
        SetColour(qmm, variant, "Qmm.OnAccentBrush", colours.OnFill);
        SetColour(qmm, variant, "Qmm.AccentTextBrush", colours.Text);
        SetColour(
            qmm,
            variant,
            "Qmm.SelBgBrush",
            Color.FromArgb(selectionAlpha, colours.Fill.R, colours.Fill.G, colours.Fill.B));
        foreach (var fluent in qmm.OfType<FluentTheme>())
        {
            if (fluent.Palettes.TryGetValue(variant, out var palette))
            {
                palette.Accent = colours.Fill;
            }
        }
    }

    private static void SetColour(QmmTheme qmm, ThemeVariant variant, string key, Color colour)
    {
        if (qmm.TryGetResource(key, variant, out var value) && value is SolidColorBrush brush)
        {
            brush.Color = colour;
        }
    }
}