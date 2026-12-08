namespace QMM.Core.Authors.Models;

/// <summary>
/// Settings for looking up a Workshop author's Steam profile. The defaults are the production values.
/// </summary>
public sealed record ModAuthorOptions
{
    /// <summary>
    /// How long reading one Steam profile may take.
    /// </summary>
    public TimeSpan ProfileTimeout { get; init; } = TimeSpan.FromSeconds(15);
}