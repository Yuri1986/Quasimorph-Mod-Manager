namespace QMM.Core.SelfRemoval.Models;

/// <summary>
/// The user's answers in the removal dialog.
/// </summary>
/// <param name="DeleteData">Also delete <see cref="QmmRemovalOptions.DataFolder" />.</param>
/// <param name="DeleteAppImage">Also delete <see cref="QmmRemovalOptions.AppImageFile" />.</param>
public sealed record QmmRemovalRequest(bool DeleteData, bool DeleteAppImage)
{
    /// <summary>
    /// Removes only what an installer would have made: the entries, or the installed copy.
    /// </summary>
    public static QmmRemovalRequest KeepData { get; } = new(false, false);
}