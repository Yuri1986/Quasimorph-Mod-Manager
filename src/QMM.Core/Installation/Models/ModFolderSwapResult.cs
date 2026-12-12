namespace QMM.Core.Installation.Models;

/// <summary>
/// The outcome of <c>IModFolderSwapper.SwapAsync</c>: the new version is in place.
/// </summary>
/// <param name="UserFilesError">
/// Why the previous version couldn't be searched for user files to keep, or <see langword="null" /> when it could (or
/// there was no previous version).
/// </param>
public sealed record ModFolderSwapResult(string? UserFilesError);