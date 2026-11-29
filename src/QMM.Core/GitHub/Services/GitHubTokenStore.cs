using QMM.Core.GitHub.Abstractions;
using QMM.Core.Secrets.Abstractions;
using QMM.Core.Secrets.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubTokenStore" /> on <see cref="ISecretStore" />, under <see cref="SecretNames.GitHubToken" />.
/// </summary>
public sealed class GitHubTokenStore(ISecretStore secrets) : IGitHubTokenStore
{
    /// <inheritdoc />
    public bool IsSet => Get() is not null;

    /// <inheritdoc />
    public string? Get() => secrets.Get(SecretNames.GitHubToken) is { } value && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    /// <inheritdoc />
    public void Set(string token)
    {
        ArgumentNullException.ThrowIfNull(token);
        if (string.IsNullOrWhiteSpace(token))
        {
            Clear();
            return;
        }

        secrets.Set(SecretNames.GitHubToken, token.Trim());
    }

    /// <inheritdoc />
    public void Clear() => secrets.Delete(SecretNames.GitHubToken);
}
