using System.Globalization;
using System.IO.Abstractions;

using QMM.Core.GameDetection.Models;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Exceptions;
using QMM.Core.Shell.Models;

namespace QMM.Core.Shell.Services;

/// <summary>
/// <see cref="IShellLauncher" /> that runs the OS's <see cref="ShellOpener" /> with the folder or file as its argument,
/// and the OS's <see cref="UrlOpener" /> with the address.
/// </summary>
public sealed class ShellLauncher : IShellLauncher
{
    // The one kind of Steam client link QMM opens: a Workshop item page, steam://url/CommunityFilePage/<id>. Other
    // steam:// links install or run games, so they stay refused.
    private const string SteamScheme = "steam";
    private const string SteamPagePrefix = QuasimorphGame.SteamClientItemPagePrefix;

    private static readonly string[] LogExtensions = [".log", ".txt"];

    private readonly ShellOpener _opener;
    private readonly UrlOpener _urlOpener;
    private readonly IEarlyExitWatcher _watcher;
    private readonly IFileSystem _fileSystem;
    private readonly ShellLauncherOptions _options;

    public ShellLauncher(
        ShellOpener opener,
        UrlOpener urlOpener,
        IEarlyExitWatcher watcher,
        IFileSystem fileSystem,
        ShellLauncherOptions options)
    {
        ArgumentNullException.ThrowIfNull(opener);
        ArgumentNullException.ThrowIfNull(urlOpener);
        ArgumentNullException.ThrowIfNull(watcher);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(options);
        _opener = opener;
        _urlOpener = urlOpener;
        _watcher = watcher;
        _fileSystem = fileSystem;
        _options = options;
    }

    /// <inheritdoc />
    public Task OpenFolderAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = _fileSystem.Path.GetFullPath(path);
        return _fileSystem.Directory.Exists(fullPath)
            ? OpenPathAsync(fullPath, cancellationToken)
            : throw new DirectoryNotFoundException($"The folder {fullPath} doesn't exist.");
    }

    /// <inheritdoc />
    public Task OpenUrlAsync(Uri url, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(url);
        return url.IsAbsoluteUri && (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp || IsSteamPage(url))
            ? OpenAddressAsync(url.AbsoluteUri, cancellationToken)
            : throw new ArgumentException($"Only http, https and Steam page addresses can be opened, not {url}.", nameof(url));
    }

    /// <inheritdoc />
    public Task OpenLogFileAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = _fileSystem.Path.GetFullPath(path);
        var extension = _fileSystem.Path.GetExtension(fullPath);
        return !LogExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)
            ? throw new ArgumentException($"Only .log and .txt files can be opened, not {fullPath}.", nameof(path))
            : _fileSystem.File.Exists(fullPath)
            ? OpenPathAsync(fullPath, cancellationToken)
            : throw new FileNotFoundException($"The file {fullPath} doesn't exist.", fullPath);
    }

    private static bool IsSteamPage(Uri url) =>
        url.Scheme == SteamScheme
        && url.OriginalString.StartsWith(SteamPagePrefix, StringComparison.OrdinalIgnoreCase)
        && url.OriginalString.Length > SteamPagePrefix.Length
        && url.OriginalString[SteamPagePrefix.Length..].All(char.IsAsciiDigit);

    private Task OpenPathAsync(string path, CancellationToken cancellationToken) =>
        OpenAsync(new ProcessRequest(_opener.FileName, [path]), path, _opener.ExitCodeIsReliable, cancellationToken);

    private Task OpenAddressAsync(string address, CancellationToken cancellationToken)
    {
        var request = _urlOpener.LeadingArgument is { } leading
            ? new ProcessRequest(_urlOpener.FileName, [leading, address])
            : new ProcessRequest(_urlOpener.FileName, [address]);
        return OpenAsync(request, address, _urlOpener.ExitCodeIsReliable, cancellationToken);
    }

    private async Task OpenAsync(
        ProcessRequest request,
        string target,
        bool exitCodeIsReliable,
        CancellationToken cancellationToken)
    {
        try
        {
            // The opener is started detached: cancelling doesn't kill it (its tree may be the browser), and a browser it
            // starts doesn't inherit QMM's pipes.
            var exitCode = await _watcher.StartAndWatchAsync(request, _options.ExitWait, cancellationToken)
                .ConfigureAwait(false);
            if (exitCodeIsReliable && exitCode is { } code && code != 0)
            {
                throw new ShellLaunchException(string.Create(
                    CultureInfo.InvariantCulture,
                    $"{request.FileName} couldn't open {target} (exit code {code})."));
            }
        }
        catch (ProcessStartException exception)
        {
            throw new ShellLaunchException($"Couldn't open {target}: {exception.Message}", exception);
        }
    }
}