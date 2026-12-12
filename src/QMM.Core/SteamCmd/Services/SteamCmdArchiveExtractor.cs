using System.IO.Abstractions;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Models;
using QMM.Core.Storage.Abstractions;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdArchiveExtractor" /> on <see cref="ISteamCmdArchiveReader" />, writing through
/// <see cref="IFileSystem" />. Every entry must stay inside the destination folder; a symbolic link is created only
/// when its target does too. Both are checked by their names, which match the disk only while no name goes through a
/// link: so an entry whose path passes through a link created earlier in the same archive is refused, and so is a link
/// whose target passes through one on its way (its last part may be a link, which stays inside). Unix execute bits in
/// the archive are reported, not applied, so the caller marks those files through the OS.
/// </summary>
public sealed class SteamCmdArchiveExtractor : ISteamCmdArchiveExtractor
{
    private const UnixFileMode AnyExecute =
        UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    private readonly IFileSystem _fileSystem;
    private readonly ISteamCmdArchiveReader _reader;
    private readonly IPathContainment _containment;

    public SteamCmdArchiveExtractor(IFileSystem fileSystem, ISteamCmdArchiveReader reader, IPathContainment containment)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(containment);
        _fileSystem = fileSystem;
        _reader = reader;
        _containment = containment;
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
        // The reader reports a damaged or cut-short archive as SteamCmdArchiveException.
        var executables = new List<string>();

        // Compared ignoring case on every OS on purpose: on a file system that ignores case, "D/L" goes through the link
        // "d/l", and refusing an archive whose names differ only in case costs nothing (Valve's has none).
        var links = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await foreach (var entry in _reader.ReadAsync(archivePath, cancellationToken).ConfigureAwait(false))
        {
            var target = ResolveInside(root, entry.Name);
            RefuseThroughLink(root, target, links, entry.Name);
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
                    CreateSymbolicLink(root, target, entry.LinkName, links);
                    _ = links.Add(target);
                    break;
                case SteamCmdArchiveEntryKind.Metadata:
                    break;
                default:
                    throw new SteamCmdArchiveException(
                        $"The SteamCMD archive has an entry of an unsupported type ({entry.TypeName}): {entry.Name}");
            }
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

    private void CreateSymbolicLink(string root, string target, string linkName, HashSet<string> links)
    {
        var parent = _fileSystem.Path.GetDirectoryName(target)!;

        // An empty link name points nowhere, and has no last part for the walk below.
        if (string.IsNullOrEmpty(linkName) || _fileSystem.Path.IsPathRooted(linkName))
        {
            throw Escapes(linkName);
        }

        RefuseTargetThroughLink(root, parent, linkName, links);
        _ = ResolveInside(root, _fileSystem.Path.GetRelativePath(root, _fileSystem.Path.Combine(parent, linkName)));
        _fileSystem.Directory.CreateDirectory(parent);
        if (_fileSystem.File.Exists(target))
        {
            _fileSystem.File.Delete(target);
        }

        _fileSystem.File.CreateSymbolicLink(target, linkName);
    }

    // The entry itself and each folder above it, up to the destination folder, must not be a link this archive made.
    private void RefuseThroughLink(string root, string target, HashSet<string> links, string entryName)
    {
        for (var path = target; path.Length > root.Length; path = _fileSystem.Path.GetDirectoryName(path)!)
        {
            if (links.Contains(path))
            {
                throw Escapes(entryName);
            }
        }
    }

    // Walks the target's parts from the link's folder as the OS does: a part followed by more parts must not leave the
    // destination folder or be a link this archive made, because ".." after a link leads to the parent of where the link
    // points.
    private void RefuseTargetThroughLink(string root, string parent, string linkName, HashSet<string> links)
    {
        var parts = linkName.Split(
            [_fileSystem.Path.DirectorySeparatorChar, _fileSystem.Path.AltDirectorySeparatorChar],
            StringSplitOptions.RemoveEmptyEntries);
        var path = parent;
        foreach (var part in parts[..^1])
        {
            if (part == ".")
            {
                continue;
            }

            path = part == ".." ? _fileSystem.Path.GetDirectoryName(path) ?? path : _fileSystem.Path.Combine(path, part);
            if (links.Contains(path) || IsOutside(root, path))
            {
                throw Escapes(linkName);
            }
        }
    }

    private string ResolveInside(string root, string entryName)
    {
        if (string.IsNullOrEmpty(entryName) || _fileSystem.Path.IsPathRooted(entryName))
        {
            throw Escapes(entryName);
        }

        var full = _fileSystem.Path.GetFullPath(_fileSystem.Path.Combine(root, entryName));
        return IsOutside(root, full) ? throw Escapes(entryName) : full;
    }

    // Compared ordinally on every OS: a security check never accepts a path only because the OS's case rule is looser.
    private bool IsOutside(string root, string fullPath) => !_containment.IsAtOrInsideExactly(root, fullPath);

    private static SteamCmdArchiveException Escapes(string entryName) =>
        new($"The SteamCMD archive has an entry outside its folder: {entryName}");
}