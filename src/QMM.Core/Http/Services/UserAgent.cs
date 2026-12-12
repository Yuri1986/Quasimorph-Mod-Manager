using System.Net.Http.Headers;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.Http.Abstractions;
using QMM.Core.Versioning.Abstractions;

namespace QMM.Core.Http.Services;

/// <summary>
/// Builds QMM's <c>User-Agent</c> header: <c>QMM/&lt;version&gt; (+https://github.com/&lt;repository&gt;)</c>.
/// GitHub's API rejects requests without one. The repository address comes from <see cref="IGitHubUrls" />.
/// </summary>
public sealed class UserAgent : IUserAgent
{
    public UserAgent(IVersionProvider versionProvider, IGitHubUrls gitHubUrls)
    {
        ArgumentNullException.ThrowIfNull(versionProvider);
        ArgumentNullException.ThrowIfNull(gitHubUrls);
        var repository = gitHubUrls.RepositoryPage(ProductInfo.UpdateRepositoryOwner, ProductInfo.UpdateRepositoryName);
        Values = [
            new(ProductInfo.Name, versionProvider.InformationalVersion),
            new($"(+{repository.AbsoluteUri})"),
        ];
    }

    /// <inheritdoc />
    public IReadOnlyList<ProductInfoHeaderValue> Values { get; }
}