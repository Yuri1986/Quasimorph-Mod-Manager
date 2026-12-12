using Avalonia.Media;

namespace QMM.App.Settings.Models;

/// <summary>
/// One choice of a setting with a fixed set of values, as the view shows it; <see cref="EnumChoiceOption{TEnum}" />
/// carries the value.
/// </summary>
/// <param name="Label">The text shown.</param>
/// <param name="Swatch">The colour shown for it, for <see cref="ChoicePresentation.Swatches" />.</param>
public abstract record ChoiceOption(string Label, Color? Swatch)
{
    /// <summary>
    /// The value's name, which the item's automation ID ends with (<c>Choice.Light</c>).
    /// </summary>
    public abstract string Name { get; }
}