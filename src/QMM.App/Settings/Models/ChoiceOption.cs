using Avalonia.Media;

namespace QMM.App.Settings.Models;

/// <summary>
/// One choice of a setting with a fixed set of values.
/// </summary>
/// <param name="Value">The value as stored (an enum name).</param>
/// <param name="Label">The text shown.</param>
/// <param name="Swatch">The colour shown for it, for <see cref="ChoicePresentation.Swatches" />.</param>
public sealed record ChoiceOption(string Value, string Label, Color? Swatch = null);