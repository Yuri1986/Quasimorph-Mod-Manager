namespace QMM.App.Settings.Models;

/// <summary>
/// One choice of a setting with a fixed set of values.
/// </summary>
/// <param name="Value">The value as stored (an enum name).</param>
/// <param name="Label">The text shown.</param>
public sealed record ChoiceOption(string Value, string Label);