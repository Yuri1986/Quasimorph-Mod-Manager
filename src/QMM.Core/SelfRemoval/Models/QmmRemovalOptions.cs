namespace QMM.Core.SelfRemoval.Models;

/// <summary>
/// What "Remove QMM from this computer" can do for the running copy.
/// </summary>
/// <param name="Kind">How the copy is removed.</param>
/// <param name="ApplicationLocation">The AppImage file, or the folder that holds the running copy.</param>
/// <param name="DataFolder">QMM's default <c>&lt;AppData&gt;</c> folder, or <see langword="null" /> when this run uses
/// another one (<c>--app-data</c>), which is never deleted.</param>
/// <param name="AppImageFile">The AppImage QMM runs from, which it may delete, or <see langword="null" />.</param>
public sealed record QmmRemovalOptions(
    QmmRemovalKind Kind,
    string ApplicationLocation,
    string? DataFolder,
    string? AppImageFile);