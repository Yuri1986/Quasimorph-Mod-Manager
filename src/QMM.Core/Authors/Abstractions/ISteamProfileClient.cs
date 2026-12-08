namespace QMM.Core.Authors.Abstractions;

/// <summary>
/// Reads a Steam user's persona name from their public profile summary, which needs no Steam Web API key.
/// </summary>
public interface ISteamProfileClient
{
    /// <summary>
    /// The persona name of <paramref name="steamId" />, or <see langword="null" /> when Steam doesn't answer, answers
    /// with an error, or the profile has no name. Network problems never throw.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<string?> GetPersonaNameAsync(ulong steamId, CancellationToken cancellationToken = default);
}