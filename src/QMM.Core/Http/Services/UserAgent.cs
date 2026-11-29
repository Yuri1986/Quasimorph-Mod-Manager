using System.Net.Http.Headers;

using QMM.Core.Http.Abstractions;
using QMM.Core.Versioning.Abstractions;

namespace QMM.Core.Http.Services;

/// <summary>
/// Builds QMM's <c>User-Agent</c> header: <c>QMM/&lt;version&gt; (+https://github.com/&lt;repository&gt;)</c>.
/// GitHub's API rejects requests without one.
/// </summary>
public sealed class UserAgent(IVersionProvider versionProvider) : IUserAgent
{
    /// <inheritdoc />
    public IReadOnlyList<ProductInfoHeaderValue> Values { get; } =
    [
        new(ProductInfo.Name, versionProvider.InformationalVersion),
        new($"(+https://github.com/{ProductInfo.UpdateRepository})"),
    ];
}