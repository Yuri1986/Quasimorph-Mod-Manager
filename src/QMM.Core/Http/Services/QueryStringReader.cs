using QMM.Core.Http.Abstractions;
using QMM.Core.Http.Models;

namespace QMM.Core.Http.Services;

/// <summary>
/// <see cref="IQueryStringReader" /> on <see cref="Uri.Query" />.
/// </summary>
public sealed class QueryStringReader : IQueryStringReader
{
    /// <inheritdoc />
    public IReadOnlyList<QueryParameter> Read(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        return !uri.IsAbsoluteUri
            ? []
            : [.. uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .Select(parts => new QueryParameter(
                Uri.UnescapeDataString(parts[0]),
                parts.Length == 2 ? Uri.UnescapeDataString(parts[1]) : null))];
    }
}