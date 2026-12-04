using System.Globalization;
using System.IO.Abstractions;

using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Exceptions;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Exceptions;
using QMM.Core.Shell.Models;

namespace QMM.Core.Shell.Services;

/// <summary>
/// <see cref="IShellLauncher" /> that runs the OS opener from <see cref="IShellOpenCommandFactory" />.
/// </summary>
public sealed class ShellLauncher(
    IShellOpenCommandFactory commands,
    IProcessRunner processRunner,
    IFileSystem fileSystem,
    ShellLauncherOptions options) : IShellLauncher
{
    // The one kind of Steam client link QMM opens: a Workshop item page, steam://url/CommunityFilePage/<id>. Other
    // steam:// links install or run games, so they stay refused.
    private const string SteamScheme = "steam";
    private const string SteamPagePrefix = "steam://url/CommunityFilePage/";

    /// <inheritdoc />
    public Task OpenFolderAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = fileSystem.Path.GetFullPath(path);
        return fileSystem.Directory.Exists(fullPath)
            ? OpenAsync(fullPath, cancellationToken)
            : throw new DirectoryNotFoundException($"The folder {fullPath} doesn't exist.");
    }

    /// <inheritdoc />
    public Task OpenUrlAsync(Uri url, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(url);
        return url.IsAbsoluteUri && (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp || IsSteamPage(url))
            ? OpenAsync(url.AbsoluteUri, cancellationToken)
            : throw new ArgumentException($"Only http, https and Steam page addresses can be opened, not {url}.", nameof(url));
    }

    private static bool IsSteamPage(Uri url) =>
        url.Scheme == SteamScheme
        && url.OriginalString.StartsWith(SteamPagePrefix, StringComparison.OrdinalIgnoreCase)
        && url.OriginalString.Length > SteamPagePrefix.Length
        && url.OriginalString[SteamPagePrefix.Length..].All(char.IsAsciiDigit);

    private async Task OpenAsync(string target, CancellationToken cancellationToken)
    {
        var command = commands.Create(target);
        try
        {
            // The opener isn't cancelled with the caller: cancelling kills its process tree, which may be the browser.
            var run = processRunner.RunAsync(command.Request, null, CancellationToken.None);
            var finished = await Task.WhenAny(run, Task.Delay(options.ExitWait, cancellationToken));
            if (finished != run)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return;
            }

            var exitCode = await run;
            if (command.ExitCodeIsReliable && exitCode != 0)
            {
                throw new ShellLaunchException(string.Create(
                    CultureInfo.InvariantCulture,
                    $"{command.Request.FileName} couldn't open {target} (exit code {exitCode})."));
            }
        }
        catch (ProcessStartException exception)
        {
            throw new ShellLaunchException($"Couldn't open {target}: {exception.Message}", exception);
        }
    }
}