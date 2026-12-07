using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Models;

namespace QMM.Core.Storage.Services;

/// <summary>
/// <see cref="IFolderCopier" /> on <see cref="IFileSystem" />. Files are copied with <c>File.Copy</c>, or through
/// <see cref="ILimitedStreamCopier" /> when a budget caps the bytes.
/// </summary>
public sealed class FolderCopier : IFolderCopier
{
    private static readonly FolderCopyOptions DefaultOptions = new();

    private readonly IFileSystem _fileSystem;
    private readonly ILimitedStreamCopier _streamCopier;
    private readonly ILogger<FolderCopier> _logger;

    public FolderCopier(IFileSystem fileSystem, ILimitedStreamCopier streamCopier, ILogger<FolderCopier> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(streamCopier);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _streamCopier = streamCopier;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task CopyAsync(
        string source,
        string destination,
        FolderCopyOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(destination);
        cancellationToken.ThrowIfCancellationRequested();

        // A recursive copy can take long, so it never runs on the caller's (UI) thread.
        return Task.Run(() => CopyFolderAsync(source, destination, options ?? DefaultOptions, cancellationToken), cancellationToken);
    }

    private async Task CopyFolderAsync(string source, string destination, FolderCopyOptions options, CancellationToken cancellationToken)
    {
        _fileSystem.Directory.CreateDirectory(destination);
        foreach (var file in _fileSystem.Directory.EnumerateFiles(source).Order(StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (options.SkipLinks && IsLink(_fileSystem.FileInfo.New(file)))
            {
                continue;
            }

            options.Budget?.CountEntry();
            await CopyFileAsync(file, _fileSystem.Path.Combine(destination, _fileSystem.Path.GetFileName(file)), options.Budget, cancellationToken)
                .ConfigureAwait(false);
        }

        foreach (var folder in _fileSystem.Directory.EnumerateDirectories(source).Order(StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (options.SkipLinks && IsLink(_fileSystem.DirectoryInfo.New(folder)))
            {
                continue;
            }

            options.Budget?.CountEntry();
            await CopyFolderAsync(folder, _fileSystem.Path.Combine(destination, _fileSystem.Path.GetFileName(folder)), options, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private async Task CopyFileAsync(string file, string destination, FolderCopyBudget? budget, CancellationToken cancellationToken)
    {
        if (budget is null)
        {
            _fileSystem.File.Copy(file, destination);
            return;
        }

        var input = _fileSystem.File.OpenRead(file);
        await using (input.ConfigureAwait(false))
        {
            await _streamCopier.CopyToFileAsync(input, destination, budget.Bytes, onProgress: null, cancellationToken).ConfigureAwait(false);
        }
    }

    private bool IsLink(IFileSystemInfo entry)
    {
        if (entry.LinkTarget is null)
        {
            return false;
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Skipped the link {LinkPath} while copying a folder", entry.FullName);
        }

        return true;
    }
}