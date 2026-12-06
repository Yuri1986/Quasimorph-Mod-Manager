using System.Net.Http.Headers;

using QMM.Core.Http.Abstractions;
using QMM.Core.Versioning.Abstractions;

namespace QMM.Core.Http.Services;

/// <summary>
/// Builds QMM's <c>User-Agent</c> header: <c>QMM/&lt;version&gt; (+https://github.com/&lt;repository&gt;)</c>.
/// GitHub's API rejects requests without one.
/// </summary>
public sealed class UserAgent : IUserAgent
{
    public UserAgent(IVersionProvider versionProvider)
    {
        ArgumentNullException.ThrowIfNull(versionProvider);
        Values = [
            new(ProductInfo.Name, versionProvider.InformationalVersion),
            new($"(+https://github.com/{ProductInfo.UpdateRepository})"),
        ];
    }

    /// <inheritdoc />
    public IReadOnlyList<ProductInfoHeaderValue> Values { get; }
}