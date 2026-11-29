using QMM.Core.Library.Models;

namespace QMM.Core.Import.Models;

/// <summary>
/// An archive or folder put into staging, with the mods found in it.
/// </summary>
/// <param name="Name">The archive's file name or the folder's name, for messages.</param>
/// <param name="StagingFolder">The staging folder holding the contents; delete it when done.</param>
/// <param name="Roots">The mods found, at least one.</param>
/// <param name="Source">The source recorded in state for every mod installed from it.</param>
public sealed record ImportPackage(string Name, string StagingFolder, IReadOnlyList<FoundModRoot> Roots, ArchiveModSource Source);