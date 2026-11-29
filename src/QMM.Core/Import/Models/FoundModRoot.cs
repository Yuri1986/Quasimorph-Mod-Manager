using QMM.Core.Library.Models;

namespace QMM.Core.Import.Models;

/// <summary>
/// A folder inside an import that holds <c>modmanifest.json</c>.
/// </summary>
/// <param name="Path">The folder's full path in staging.</param>
/// <param name="RelativePath">The folder's path relative to the import, with <c>/</c> separators; <c>.</c> for the
/// import itself.</param>
/// <param name="Manifest">Its manifest, or why it is invalid.</param>
public sealed record FoundModRoot(string Path, string RelativePath, ManifestReadResult Manifest)
{
    /// <summary>
    /// The manifest's <c>UniqueModName</c>, or <see langword="null" /> when the manifest is invalid.
    /// </summary>
    public string? UniqueModName => Manifest.Manifest?.UniqueModName;
}