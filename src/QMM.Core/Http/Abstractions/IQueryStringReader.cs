using QMM.Core.Http.Models;

namespace QMM.Core.Http.Abstractions;

/// <summary>
/// Splits a URI's query string into its parameters.
/// </summary>
public interface IQueryStringReader
{
    /// <summary>
    /// The parameters of <paramref name="uri" />'s query, in order, with names and values unescaped. Empty pairs
    /// (<c>&amp;&amp;</c>) are left out; a name without <c>=</c> has a <see langword="null" /> value.
    /// </summary>
    IReadOnlyList<QueryParameter> Read(Uri uri);
}