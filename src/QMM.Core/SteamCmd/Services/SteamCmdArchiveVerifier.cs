using System.IO.Hashing;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdArchiveVerifier" /> on <see cref="ISteamCmdArchiveReader" />. Every zip entry is decompressed and its
/// CRC-32 compared with the one the zip records (the BCL reader doesn't check it), and every tar entry is read through, so a corrupted or cut-short download fails here (the
/// downloader also checks the length against <c>Content-Length</c>).
/// Valve publishes no checksum for the archive and replaces it with each SteamCMD release, so there is no hash to
/// compare against; the HTTPS download from Valve's server is what vouches for its origin.
/// </summary>
public sealed class SteamCmdArchiveVerifier : ISteamCmdArchiveVerifier
{
    private readonly ISteamCmdArchiveReader _reader;

    public SteamCmdArchiveVerifier(ISteamCmdArchiveReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        _reader = reader;
    }

    /// <inheritdoc />
    public async Task VerifyAsync(string archivePath, string executableName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(archivePath);
        ArgumentNullException.ThrowIfNull(executableName);

        var hasExecutable = false;
        try
        {
            await foreach (var entry in _reader.ReadAsync(archivePath, cancellationToken).ConfigureAwait(false))
            {
                hasExecutable |= entry.Kind == SteamCmdArchiveEntryKind.File && IsTopLevel(entry.Name, executableName);
                if (entry.Crc32 is { } expected)
                {
                    var crc = new Crc32();
                    await entry.ReadContentAsync(content => crc.AppendAsync(content, cancellationToken)).ConfigureAwait(false);
                    if (crc.GetCurrentHashAsUInt32() != expected)
                    {
                        throw new InvalidDataException($"{entry.Name} doesn't match its checksum");
                    }
                }
                else
                {
                    await entry.ReadContentAsync(content => content.CopyToAsync(Stream.Null, cancellationToken)).ConfigureAwait(false);
                }
            }
        }
        catch (Exception exception) when (exception is InvalidDataException or EndOfStreamException)
        {
            throw new SteamCmdArchiveException($"The SteamCMD archive is damaged: {exception.Message}", exception);
        }

        if (!hasExecutable)
        {
            throw new SteamCmdArchiveException($"The SteamCMD archive doesn't contain {executableName}.");
        }
    }

    private static bool IsTopLevel(string entryName, string executableName) =>
        string.Equals(
            entryName.StartsWith("./", StringComparison.Ordinal) ? entryName[2..] : entryName,
            executableName,
            StringComparison.Ordinal);
}