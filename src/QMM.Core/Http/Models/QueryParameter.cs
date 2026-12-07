namespace QMM.Core.Http.Models;

/// <summary>
/// One <c>name=value</c> pair of a query string, both unescaped.
/// </summary>
/// <param name="Name">The parameter's name.</param>
/// <param name="Value">The parameter's value, or <see langword="null" /> when it has no <c>=</c>.</param>
public sealed record QueryParameter(string Name, string? Value);