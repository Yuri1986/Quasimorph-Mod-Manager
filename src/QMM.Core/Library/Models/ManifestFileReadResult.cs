namespace QMM.Core.Library.Models;

/// <summary>
/// What <c>IModManifestReader</c> found in a folder: no manifest, a manifest that couldn't be read, or the parsed
/// manifest. Callers word the problem themselves.
/// </summary>
/// <param name="Path">The manifest's path, or <see langword="null" /> when the folder has none.</param>
/// <param name="Manifest">The parsed manifest (valid or invalid) when it could be read.</param>
/// <param name="ReadError">The I/O error when the file was found but couldn't be read.</param>
public sealed record ManifestFileReadResult(string? Path, ManifestReadResult? Manifest, Exception? ReadError)
{
    /// <summary>
    /// The result for a folder without <c>modmanifest.json</c>.
    /// </summary>
    public static readonly ManifestFileReadResult NotFound = new(null, null, null);

    /// <summary>
    /// Whether the folder has a manifest.
    /// </summary>
    public bool Found => Path is not null;
}