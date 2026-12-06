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
public sealed class ShellLauncher : IShellLauncher
{
    // The one kind of Steam client link QMM opens: a Workshop item page, steam://url/CommunityFilePage/<id>. Other
    // steam:// links install or run games, so they stay refused.
    private const string SteamScheme = "steam";
    private const string SteamPagePrefix = "steam://url/CommunityFilePage/";

    private static readonly string[] LogExtensions = [".log", ".txt"];

    private readonly IShellOpenCommandFactory _commands;
    private readonly IProcessRunner _processRunner;
    private readonly IFileSystem _fileSystem;
    private readonly ShellLauncherOptions _options;
    private readonly TimeProvider _time;

    public ShellLauncher(
        IShellOpenCommandFactory commands,
        IProcessRunner processRunner,
        IFileSystem fileSystem,
        ShellLauncherOptions options,
        TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(processRunner);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(time);
        _commands = commands;
        _processRunner = processRunner;
        _fileSystem = fileSystem;
        _options = options;
        _time = time;
    }

    /// <inheritdoc />
    public Task OpenFolderAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = _fileSystem.Path.GetFullPath(path);
        return _fileSystem.Directory.Exists(fullPath)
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

    /// <inheritdoc />
    public Task OpenLogFileAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = _fileSystem.Path.GetFullPath(path);
        var extension = _fileSystem.Path.GetExtension(fullPath);
        return !LogExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)
            ? throw new ArgumentException($"Only .log and .txt files can be opened, not {fullPath}.", nameof(path))
            : _fileSystem.File.Exists(fullPath)
            ? OpenAsync(fullPath, cancellationToken)
            : throw new FileNotFoundException($"The file {fullPath} doesn't exist.", fullPath);
    }

    private static bool IsSteamPage(Uri url) =>
        url.Scheme == SteamScheme
        && url.OriginalString.StartsWith(SteamPagePrefix, StringComparison.OrdinalIgnoreCase)
        && url.OriginalString.Length > SteamPagePrefix.Length
        && url.OriginalString[SteamPagePrefix.Length..].All(char.IsAsciiDigit);

    private async Task OpenAsync(string target, CancellationToken cancellationToken)
    {
        var command = _commands.Create(target);
        try
        {
            // The opener isn't cancelled with the caller: cancelling kills its process tree, which may be the browser.
            var run = _processRunner.RunAsync(command.Request, null, CancellationToken.None);
            var finished = await Task.WhenAny(run, Task.Delay(_options.ExitWait, _time, cancellationToken)).ConfigureAwait(false);
            if (finished != run)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return;
            }

            var exitCode = await run.ConfigureAwait(false);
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