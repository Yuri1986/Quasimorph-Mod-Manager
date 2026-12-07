using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopScriptSource" /> that reads the bundled script at <see cref="WorkshopScriptLocation" /> and the
/// copy at <see cref="IAppDataPaths.WorkshopScriptFile" /> each time, so an edited script takes effect on the next page
/// without restarting QMM. The copy wins only when its version line (<see cref="IWorkshopScriptVersionReader" />) is
/// higher than the bundled script's, so a stale copy never masks a fix that ships in a release. Which file is used,
/// and why a copy is ignored, is logged once per change. Register it as a singleton: it remembers what it last logged.
/// </summary>
public sealed class FileWorkshopScriptSource : IWorkshopScriptSource
{
    private readonly IFileSystem _fileSystem;
    private readonly WorkshopScriptLocation _location;
    private readonly IAppDataPaths _paths;
    private readonly IWorkshopScriptVersionReader _versions;
    private readonly ILogger<FileWorkshopScriptSource> _logger;
    private string? _lastLogged;
    private string? _lastBundledReadError;
    private string? _lastCopyReadError;

    public FileWorkshopScriptSource(
        IFileSystem fileSystem,
        WorkshopScriptLocation location,
        IAppDataPaths paths,
        IWorkshopScriptVersionReader versions,
        ILogger<FileWorkshopScriptSource> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(versions);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _location = location;
        _paths = paths;
        _versions = versions;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<string?> ReadAsync(CancellationToken cancellationToken = default)
    {
        var bundledPath = _location.Path;
        var (bundled, bundledError) = await TryReadAsync(bundledPath, cancellationToken).ConfigureAwait(false);
        LogReadError(ref _lastBundledReadError, bundledPath, bundledError);
        var copyPath = _paths.WorkshopScriptFile;
        var (copy, copyError) = await TryReadAsync(copyPath, cancellationToken).ConfigureAwait(false);
        LogReadError(ref _lastCopyReadError, copyPath, copyError);
        return Choose(bundledPath, bundled, copyPath, copy);
    }

    // The copy when its version is higher than the bundled script's, otherwise the bundled script; the choice and the
    // reason a copy is ignored are logged once per change.
    private string? Choose(string bundledPath, string? bundled, string copyPath, string? copy)
    {
        var bundledVersion = bundled is null ? null : _versions.ReadVersion(bundled);
        if (copy is null)
        {
            if (bundled is not null && ShouldLog($"bundled:{bundledVersion}") && _logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Using the bundled Workshop page script {ScriptPath} (version {Version})", bundledPath, bundledVersion);
            }

            return bundled;
        }

        var copyVersion = _versions.ReadVersion(copy);
        if (copyVersion is null)
        {
            if (ShouldLog($"unversioned:{bundledVersion}"))
            {
                _logger.LogWarning(
                    "Ignored the Workshop page script {CopyPath}: its first line isn't \"// qmm-workshop-script: <version>\"; using {ScriptPath} (version {Version})",
                    copyPath,
                    bundledPath,
                    bundledVersion);
            }

            return bundled;
        }

        // A bundled script without a version line counts as older than any versioned copy.
        if (bundled is not null && bundledVersion >= copyVersion)
        {
            if (ShouldLog($"older:{copyVersion}:{bundledVersion}"))
            {
                _logger.LogWarning(
                    "Ignored the Workshop page script {CopyPath} (version {CopyVersion}): it isn't newer than {ScriptPath} (version {Version})",
                    copyPath,
                    copyVersion,
                    bundledPath,
                    bundledVersion);
            }

            return bundled;
        }

        if (ShouldLog($"copy:{copyVersion}:{bundledVersion}") && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Using the Workshop page script {CopyPath} (version {CopyVersion}) instead of {ScriptPath} (version {Version})",
                copyPath,
                copyVersion,
                bundledPath,
                bundledVersion);
        }

        return copy;
    }

    private bool ShouldLog(string choice) => ShouldLog(ref _lastLogged, choice);

    private static bool ShouldLog(ref string? last, string? choice) => Interlocked.Exchange(ref last, choice) != choice;

    // A file that exists but can't be read is logged once per path until it reads again or fails differently; a
    // missing file is normal (the copy usually doesn't exist) and is left to the choice logged above.
    private void LogReadError(ref string? last, string path, Exception? error)
    {
        if (ShouldLog(ref last, error is null ? null : $"{error.GetType().FullName}:{error.Message}") && error is not null)
        {
            _logger.LogWarning(error, "Couldn't read the Workshop page script {ScriptPath}", path);
        }
    }

    private async Task<(string? Script, Exception? Error)> TryReadAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            var script = await _fileSystem.File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            return (string.IsNullOrWhiteSpace(script) ? null : script, null);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return (null, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return (null, exception);
        }
    }
}