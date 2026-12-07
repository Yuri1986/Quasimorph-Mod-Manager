using Avalonia.Media;

namespace QMM.App.Theme.Models;

/// <summary>
/// The colours of the default accent (Orange) and the text on any accent fill: the one place for them, read by
/// <c>AccentPalette</c> and by the theme's XAML (<c>QmmTheme</c>, <c>Palette</c>), whose accent brushes start orange.
/// </summary>
public static class DefaultAccentColours
{
    /// <summary>
    /// Orange's fill on the dark variant.
    /// </summary>
    public static readonly Color DarkFill = Color.Parse("#E8833A");

    /// <summary>
    /// Orange's text colour on the dark variant.
    /// </summary>
    public static readonly Color DarkText = Color.Parse("#F09A58");

    /// <summary>
    /// Orange's fill and text colour on the light variant.
    /// </summary>
    public static readonly Color LightFill = Color.Parse("#B04E16");

    /// <summary>
    /// The text on an accent fill on the dark variant, for every accent.
    /// </summary>
    public static readonly Color DarkOnFill = Color.Parse("#14110F");

    /// <summary>
    /// The text on an accent fill on the light variant, for every accent.
    /// </summary>
    public static readonly Color LightOnFill = Colors.White;
}