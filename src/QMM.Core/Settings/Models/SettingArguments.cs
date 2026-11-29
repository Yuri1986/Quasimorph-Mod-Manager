namespace QMM.Core.Settings.Models;

/// <summary>
/// The command-line arguments of the form <c>--&lt;Setting&gt;=&lt;value&gt;</c>, the last settings layer.
/// </summary>
/// <param name="Values">The arguments, as given.</param>
public sealed record SettingArguments(IReadOnlyList<string> Values);