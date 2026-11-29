using QMM.Core.Trash.Models;

namespace QMM.Core.Removal.Models;

/// <summary>
/// The outcome of <c>IModRemover.RemoveAsync</c>.
/// </summary>
/// <param name="Folder">The removed folder's name.</param>
/// <param name="UniqueModName">Its <c>UniqueModName</c>, when its manifest was valid.</param>
/// <param name="Trash">Where the folder went.</param>
/// <param name="LoadOrderUpdated">Whether the name was removed from <c>Order</c> and <c>Disabled</c>.</param>
/// <param name="Warnings">Things the user should know, in plain words.</param>
public sealed record ModRemovalResult(
    string Folder,
    string? UniqueModName,
    TrashResult Trash,
    bool LoadOrderUpdated,
    IReadOnlyList<string> Warnings);