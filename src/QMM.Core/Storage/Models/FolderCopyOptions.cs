namespace QMM.Core.Storage.Models;

/// <summary>
/// How <see cref="Abstractions.IFolderCopier" /> copies a folder.
/// </summary>
/// <param name="SkipLinks">
/// True to leave out symbolic links and junctions (logged at Debug), so a copy never reaches outside the folder.
/// </param>
/// <param name="Budget">
/// When set, every entry is counted and every byte is spent from it, and its exceptions stop the copy.
/// </param>
public sealed record FolderCopyOptions(bool SkipLinks = false, FolderCopyBudget? Budget = null);