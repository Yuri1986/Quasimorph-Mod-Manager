namespace QMM.Core.Settings.Abstractions;

/// <summary>
/// Says whether the GitHub token is set, without exposing it.
/// </summary>
public interface IGitHubTokenStatus
{
    /// <summary>
    /// Whether a token is stored.
    /// </summary>
    bool IsSet { get; }
}