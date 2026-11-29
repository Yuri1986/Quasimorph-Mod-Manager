namespace QMM.App.Import.Abstractions;

/// <summary>
/// The one-time notice before the first archive or GitHub install: mods run code with the game's permissions, so
/// install only from sources you trust (spec "From GitHub", trust notice).
/// </summary>
public interface ITrustNotice
{
    /// <summary>
    /// Shows the notice unless the user has already confirmed it, and remembers a confirmation.
    /// </summary>
    /// <returns><see langword="true" /> when the install may go on (confirmed now or before); <see langword="false" />
    /// when the user cancelled, in which case the notice shows again next time.</returns>
    Task<bool> AcknowledgeAsync(CancellationToken cancellationToken = default);
}