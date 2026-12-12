using Avalonia.Media;

namespace QMM.App.Settings.Models;

/// <summary>
/// One choice of a setting whose values are an enum.
/// </summary>
/// <typeparam name="TEnum">The setting's enum.</typeparam>
/// <param name="Value">The value it stands for.</param>
/// <param name="Label">The text shown.</param>
/// <param name="Swatch">The colour shown for it, for <see cref="ChoicePresentation.Swatches" />.</param>
public sealed record EnumChoiceOption<TEnum>(TEnum Value, string Label, Color? Swatch = null) : ChoiceOption(Label, Swatch)
    where TEnum : struct, Enum
{
    /// <inheritdoc />
    public override string Name => Value.ToString();
}