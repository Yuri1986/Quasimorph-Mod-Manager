using QMM.Core.GitHub.Abstractions;
using QMM.Core.Secrets.Abstractions;
using QMM.Core.Secrets.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubTokenStore" /> on <see cref="ISecretStore" />, under <see cref="SecretNames.GitHubToken" />.
/// </summary>
public sealed class GitHubTokenStore : IGitHubTokenStore
{
    private readonly ISecretStore _secrets;

    public GitHubTokenStore(ISecretStore secrets)
    {
        ArgumentNullException.ThrowIfNull(secrets);
        _secrets = secrets;
    }

    /// <inheritdoc />
    public bool IsSet => Get() is not null;

    /// <inheritdoc />
    public string? Get() => _secrets.Get(SecretNames.GitHubToken) is { } value && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    /// <inheritdoc />
    public void Set(string token)
    {
        ArgumentNullException.ThrowIfNull(token);
        if (string.IsNullOrWhiteSpace(token))
        {
            Clear();
            return;
        }

        _secrets.Set(SecretNames.GitHubToken, token.Trim());
    }

    /// <inheritdoc />
    public void Clear() => _secrets.Delete(SecretNames.GitHubToken);
}