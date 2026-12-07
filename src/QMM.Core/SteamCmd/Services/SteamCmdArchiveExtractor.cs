using System.IO.Abstractions;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdArchiveExtractor" /> on <see cref="ISteamCmdArchiveReader" />, writing through
/// <see cref="IFileSystem" />. Every entry must stay inside the destination folder; a symbolic link is created only
/// when its target does too. Unix execute bits in the archive are reported, not applied, so the caller marks those
/// files through the OS.
/// </summary>
public sealed class SteamCmdArchiveExtractor : ISteamCmdArchiveExtractor
{
    private const UnixFileMode AnyExecute =
        UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    private readonly IFileSystem _fileSystem;
    private readonly ISteamCmdArchiveReader _reader;

    public SteamCmdArchiveExtractor(IFileSystem fileSystem, ISteamCmdArchiveReader reader)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(reader);
        _fileSystem = fileSystem;
        _reader = reader;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> ExtractAsync(
        string archivePath,
        string destinationFolder,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(archivePath);
        ArgumentNullException.ThrowIfNull(destinationFolder);

        var root = _fileSystem.Path.GetFullPath(destinationFolder);
        _fileSystem.Directory.CreateDirectory(root);
        var executables = new List<string>();
        try
        {
            await foreach (var entry in _reader.ReadAsync(archivePath, cancellationToken).ConfigureAwait(false))
            {
                var target = ResolveInside(root, entry.Name);
                switch (entry.Kind)
                {
                    case SteamCmdArchiveEntryKind.Directory:
                        _fileSystem.Directory.CreateDirectory(target);
                        break;
                    case SteamCmdArchiveEntryKind.File:
                        await WriteFileAsync(target, entry, cancellationToken).ConfigureAwait(false);
                        if ((entry.Mode & AnyExecute) != 0)
                        {
                            executables.Add(target);
                        }

                        break;
                    case SteamCmdArchiveEntryKind.SymbolicLink:
                        CreateSymbolicLink(root, target, entry.LinkName);
                        break;
                    case SteamCmdArchiveEntryKind.Metadata:
                        break;
                    default:
                        throw new SteamCmdArchiveException(
                            $"The SteamCMD archive has an entry of an unsupported type ({entry.TypeName}): {entry.Name}");
                }
            }
        }
        catch (Exception exception) when (exception is InvalidDataException or EndOfStreamException)
        {
            // EndOfStreamException: the archive was cut short, for example by an interrupted download.
            throw new SteamCmdArchiveException($"The SteamCMD archive is damaged: {exception.Message}", exception);
        }

        return executables;
    }

    private async Task WriteFileAsync(string target, SteamCmdArchiveEntry entry, CancellationToken cancellationToken)
    {
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(target)!);
        var output = _fileSystem.File.Create(target);
        await using (output.ConfigureAwait(false))
        {
            await entry.ReadContentAsync(content => content.CopyToAsync(output, cancellationToken)).ConfigureAwait(false);
        }
    }
    private void CreateSymbolicLink(string root, string target, string linkName)
    {
        var parent = _fileSystem.Path.GetDirectoryName(target)!;
        if (_fileSystem.Path.IsPathRooted(linkName))
        {
            throw Escapes(linkName);
        }

        _ = ResolveInside(root, _fileSystem.Path.GetRelativePath(root, _fileSystem.Path.Combine(parent, linkName)));
        _fileSystem.Directory.CreateDirectory(parent);
        if (_fileSystem.File.Exists(target))
        {
            _fileSystem.File.Delete(target);
        }

        _fileSystem.File.CreateSymbolicLink(target, linkName);
    }

    private string ResolveInside(string root, string entryName)
    {
        if (string.IsNullOrEmpty(entryName) || _fileSystem.Path.IsPathRooted(entryName))
        {
            throw Escapes(entryName);
        }

        var full = _fileSystem.Path.GetFullPath(_fileSystem.Path.Combine(root, entryName));
        var relative = _fileSystem.Path.GetRelativePath(root, full);
        return relative == ".." || relative.StartsWith(".." + _fileSystem.Path.DirectorySeparatorChar, StringComparison.Ordinal)
            || _fileSystem.Path.IsPathRooted(relative)
            ? throw Escapes(entryName)
            : full;
    }

    private static SteamCmdArchiveException Escapes(string entryName) =>
        new($"The SteamCMD archive has an entry outside its folder: {entryName}");
}