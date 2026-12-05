using Microsoft.Extensions.Logging;

using QMM.App.SelfUpdate.Abstractions;
using QMM.App.Startup.Models;
using QMM.Core;
using QMM.Core.GitHub.Abstractions;

using Velopack.Sources;

namespace QMM.App.SelfUpdate.Services;

/// <summary>
/// <see cref="IVelopackUpdateSourceFactory" />: Velopack's GitHub source on <c>ProductInfo.UpdateRepository</c>, with the
/// stored GitHub token read per request. When <see cref="StartupOptions.UpdateFeed" /> is set (the test-only
/// <c>--update-feed</c> switch, never saved), every request goes to that feed instead: an <c>http</c> or <c>https</c>
/// URL becomes a web source, anything else a local folder. Register it as a singleton: the feed is chosen, and its
/// warning logged, once.
/// </summary>
public sealed class VelopackUpdateSourceFactory : IVelopackUpdateSourceFactory
{
    private const string RepositoryUrl = "https://github.com/" + ProductInfo.UpdateRepository;

    private readonly IGitHubTokenStore _token;
    private readonly string? _feed;
    private readonly bool _feedIsUrl;

    /// <summary>
    /// Chooses the feed and logs a warning when it isn't GitHub.
    /// </summary>
    public VelopackUpdateSourceFactory(StartupOptions options, IGitHubTokenStore token, ILogger<VelopackUpdateSourceFactory> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _token = token;
        if (string.IsNullOrWhiteSpace(options.UpdateFeed))
        {
            return;
        }

        _feedIsUrl = Uri.TryCreate(options.UpdateFeed, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        _feed = _feedIsUrl ? options.UpdateFeed : Path.GetFullPath(options.UpdateFeed);
        logger.LogWarning("QMM updates come from the test feed {UpdateFeed} (--update-feed), not from GitHub", _feed);
    }

    /// <inheritdoc />
    public IUpdateSource Create(bool includePrereleases)
    {
        return _feed is null
            ? new GithubSource(RepositoryUrl, _token.Get(), includePrereleases, downloader: null)
            : _feedIsUrl ? new SimpleWebSource(_feed, downloader: null) : new SimpleFileSource(new DirectoryInfo(_feed));
    }
}