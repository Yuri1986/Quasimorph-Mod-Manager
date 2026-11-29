namespace QMM.Core.Library.Models;

/// <summary>
/// The outcome of reading a mod folder's <c>modmanifest.json</c>.
/// </summary>
public enum ManifestStatus
{
    /// <summary>
    /// The manifest was read and has a <c>UniqueModName</c>.
    /// </summary>
    Valid,

    /// <summary>
    /// The folder has no <c>modmanifest.json</c>.
    /// </summary>
    Missing,

    /// <summary>
    /// The file exists but isn't a usable manifest (invalid JSON, wrong types, no <c>UniqueModName</c>, unreadable).
    /// </summary>
    Invalid,
}