namespace QMM.Core.ModUpdates.Models;

/// <summary>
/// Where one mod's update is, for the download strip.
/// </summary>
public enum ModUpdateItemStage
{
    /// <summary>Picked for update, not started yet.</summary>
    Waiting,

    /// <summary>Its new files are being downloaded.</summary>
    Downloading,

    /// <summary>Downloaded; being installed into its folder.</summary>
    Installing,

    /// <summary>Updated.</summary>
    Updated,

    /// <summary>The update failed; the mod keeps its old files.</summary>
    Failed,

    /// <summary>The update was cancelled.</summary>
    Cancelled,
}