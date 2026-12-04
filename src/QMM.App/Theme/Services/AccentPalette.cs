using Avalonia.Media;

using QMM.App.Theme.Abstractions;
using QMM.App.Theme.Models;
using QMM.Core.Settings.Models;

namespace QMM.App.Theme.Services;

/// <summary>
/// <see cref="IAccentPalette" /> with the six accents of the spec's "Appearance" section.
/// </summary>
public sealed class AccentPalette : IAccentPalette
{
    private static readonly Color DarkOnFill = Color.Parse("#14110F");
    private static readonly Color LightOnFill = Colors.White;

    /// <inheritdoc />
    public AccentPair Get(AccentSetting accent) => accent switch
    {
        AccentSetting.Red => Pair("#E5534B", "#EE7770", "#B3261E"),
        AccentSetting.Green => Pair("#56B870", "#74C98A", "#1F7A3D"),
        AccentSetting.Teal => Pair("#3DB8A8", "#5CCABB", "#0E7A6D"),
        AccentSetting.Blue => Pair("#4C8DF0", "#78A9F5", "#1F5FC4"),
        AccentSetting.Purple => Pair("#A27AF0", "#B898F5", "#6B3FC4"),
        _ => Pair("#E8833A", "#F09A58", "#B04E16"),
    };

    private static AccentPair Pair(string darkFill, string darkText, string light) =>
        new(
            new AccentColours(Color.Parse(darkFill), DarkOnFill, Color.Parse(darkText)),
            new AccentColours(Color.Parse(light), LightOnFill, Color.Parse(light)));
}