using QMM.Core.Library.Models;

namespace QMM.Core.Library.Abstractions;

/// <summary>
/// Finds and reads a folder's <c>modmanifest.json</c>, matching its name case-insensitively.
/// </summary>
public interface IModManifestReader
{
    /// <summary>
    /// The path of the manifest directly in <paramref name="folder" />, or <see langword="null" />.
    /// </summary>
    string? Find(string folder);

    /// <summary>
    /// Finds the manifest in <paramref name="folder" /> and parses it. An I/O error while reading is returned in
    /// <see cref="ManifestFileReadResult.ReadError" />, not thrown.
    /// </summary>
    Task<ManifestFileReadResult> ReadAsync(string folder, CancellationToken cancellationToken = default);
}