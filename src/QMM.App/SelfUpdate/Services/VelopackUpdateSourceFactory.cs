using Microsoft.Extensions.Logging;

using QMM.App.SelfUpdate.Abstractions;
using QMM.App.Startup.Models;
using QMM.Core;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.SelfUpdate.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Versioning.Abstractions;

using Velopack.Sources;

namespace QMM.App.SelfUpdate.Services;

/// <summary>
/// <see cref="IVelopackUpdateSourceFactory" />: Velopack's GitHub source on <c>ProductInfo.UpdateRepository</c>, with the
/// stored GitHub token read per request, as a <see cref="ChannelGithubSource" /> that offers only the update channel's
/// releases (ADR 0013). When <see cref="StartupOptions.UpdateFeed" /> is set (the test-only
/// <c>--update-feed</c> switch, never saved), every request goes to that feed instead: an <c>http</c> or <c>https</c>
/// URL becomes a web source, anything else a local folder. Register it as a singleton: the feed is chosen, and its
/// warning logged, once.
/// </summary>
public sealed class VelopackUpdateSourceFactory : IVelopackUpdateSourceFactory
{
    private readonly IGitHubTokenStore _token;
    private readonly IUpdateChannelPolicy _channels;
    private readonly ISemanticVersionComparer _versions;
    private readonly string _repositoryUrl;
    private readonly string? _feed;
    private readonly bool _feedIsUrl;

    /// <summary>
    /// Chooses the feed and logs a warning when it isn't GitHub.
    /// </summary>
    public VelopackUpdateSourceFactory(
        StartupOptions options,
        IGitHubTokenStore token,
        IUpdateChannelPolicy channels,
        ISemanticVersionComparer versions,
        IModPageLinks pageLinks,
        ILogger<VelopackUpdateSourceFactory> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(token);
        ArgumentNullException.ThrowIfNull(channels);
        ArgumentNullException.ThrowIfNull(versions);
        ArgumentNullException.ThrowIfNull(pageLinks);
        ArgumentNullException.ThrowIfNull(logger);
        _token = token;
        _channels = channels;
        _versions = versions;
        _repositoryUrl = pageLinks.GitHubRepositoryPage(ProductInfo.UpdateRepositoryOwner, ProductInfo.UpdateRepositoryName).AbsoluteUri;
        if (string.IsNullOrWhiteSpace(options.UpdateFeed))
        {
            return;
        }

        _feedIsUrl = Uri.TryCreate(options.UpdateFeed, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        _feed = _feedIsUrl ? options.UpdateFeed : Path.GetFullPath(options.UpdateFeed);
        logger.LogWarning("QMM updates come from the test feed {UpdateFeed} (--update-feed), not from GitHub", _feed);
    }

    // Velopack's SimpleFileSource takes a System.IO.DirectoryInfo; QMM never touches the folder itself
    // (BannedSymbols.txt, ADR 0019).
#pragma warning disable RS0030
    /// <inheritdoc />
    public IUpdateSource Create(QmmUpdateChannel channel) =>
        _feed is not null
            ? _feedIsUrl ? new SimpleWebSource(_feed, downloader: null) : new SimpleFileSource(new DirectoryInfo(_feed))
            : new ChannelGithubSource(_repositoryUrl, _token.Get(), tags => _channels.Eligible(channel, tags), _versions);
#pragma warning restore RS0030
}