namespace QMM.Core.GitHub.Models;

/// <summary>
/// Where and how QMM talks to the GitHub REST API. Tests replace the timeout.
/// </summary>
public sealed record GitHubApiOptions
{
    /// <summary>
    /// GitHub's own API address, the default <see cref="BaseAddress" />.
    /// </summary>
    public static readonly Uri GitHubBaseAddress = new("https://api.github.com/");

    /// <summary>
    /// The API's base address: GitHub's, or a local fake in the E2E tests (<c>--github-api</c>).
    /// </summary>
    public Uri BaseAddress { get; init; } = GitHubBaseAddress;

    /// <summary>
    /// How long one API request may take.
    /// </summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How many releases the pre-release lookup reads (the newest first).
    /// </summary>
    public int ReleasesPageSize { get; init; } = 20;
}