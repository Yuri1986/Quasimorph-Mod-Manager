namespace QMM.Core.GitHub.Models;

/// <summary>
/// Where and how QMM talks to the GitHub REST API. Tests replace the timeout.
/// </summary>
public sealed record GitHubApiOptions
{
    /// <summary>
    /// The API's base address.
    /// </summary>
    public Uri BaseAddress { get; init; } = new("https://api.github.com/");

    /// <summary>
    /// How long one API request may take.
    /// </summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How many releases the pre-release lookup reads (the newest first).
    /// </summary>
    public int ReleasesPageSize { get; init; } = 20;
}
