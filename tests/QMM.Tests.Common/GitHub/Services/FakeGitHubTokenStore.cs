using QMM.Core.GitHub.Abstractions;

namespace QMM.Tests.Common.GitHub.Services;

/// <summary>
/// <see cref="IGitHubTokenStore" /> in memory. <see cref="Failure" />, when set, is thrown by <see cref="Set" /> and
/// <see cref="Clear" />.
/// </summary>
public sealed class FakeGitHubTokenStore : IGitHubTokenStore
{
    /// <summary>
    /// The stored token, or <see langword="null" />.
    /// </summary>
    public string? Token { get; set; }

    /// <summary>
    /// Thrown by the next changes, when set.
    /// </summary>
    public Exception? Failure { get; set; }

    /// <inheritdoc />
    public bool IsSet => Token is not null;

    /// <inheritdoc />
    public string? Get() => Token;

    /// <inheritdoc />
    public void Set(string token)
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        Token = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
    }

    /// <inheritdoc />
    public void Clear()
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        Token = null;
    }
}
