namespace QMM.Core.Library.Models;

/// <summary>
/// A manifest, or why there is none. Never an exception: a bad manifest is a problem to show, not a crash.
/// </summary>
/// <param name="Status">Whether the manifest is valid, missing or invalid.</param>
/// <param name="Manifest">The manifest when <paramref name="Status" /> is <see cref="ManifestStatus.Valid" />.</param>
/// <param name="Error">Why the manifest is invalid, in plain words; <see langword="null" /> otherwise.</param>
public sealed record ManifestReadResult(ManifestStatus Status, ModManifest? Manifest, string? Error)
{
    /// <summary>
    /// The result for a folder without <c>modmanifest.json</c>.
    /// </summary>
    public static readonly ManifestReadResult Missing = new(ManifestStatus.Missing, null, null);
}