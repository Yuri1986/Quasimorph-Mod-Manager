using System.Net.Http.Headers;

namespace QMM.Core.Http.Abstractions;

/// <summary>
/// Supplies the <c>User-Agent</c> header values QMM sends with every HTTP request.
/// </summary>
public interface IUserAgent
{
    /// <summary>
    /// The header values, in order.
    /// </summary>
    IReadOnlyList<ProductInfoHeaderValue> Values { get; }
}