using QMM.Core.Library.Models;

namespace QMM.Core.Installation.Models;

/// <summary>
/// A staged mod's root folder and its manifest.
/// </summary>
/// <param name="Path">The full path of the folder holding <c>modmanifest.json</c>.</param>
/// <param name="Manifest">The parsed manifest.</param>
public sealed record ModRoot(string Path, ModManifest Manifest);