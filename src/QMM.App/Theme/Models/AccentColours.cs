using Avalonia.Media;

namespace QMM.App.Theme.Models;

/// <summary>
/// One accent colour on one theme variant: the fill, the text drawn on the fill, and the accent used as text on the
/// neutral base (lighter on dark, so it stays readable).
/// </summary>
public sealed record AccentColours(Color Fill, Color OnFill, Color Text);