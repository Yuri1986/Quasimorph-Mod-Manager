using QMM.Core.Settings.Abstractions;

namespace QMM.Core.Settings.Services;

/// <summary>
/// <see cref="IGitHubTokenStatus" /> until the token's protected storage exists (F17): no token can be stored yet,
/// so it is never set.
/// </summary>
public sealed class UnsetGitHubTokenStatus : IGitHubTokenStatus
{
    /// <inheritdoc />
    public bool IsSet => false;
}