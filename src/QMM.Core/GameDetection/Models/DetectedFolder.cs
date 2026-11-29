namespace QMM.Core.GameDetection.Models;

/// <summary>
/// A folder that a detector found and that exists. It isn't validated beyond that: the user confirms it, and the
/// settings validators decide whether it is usable.
/// </summary>
/// <param name="Path">The absolute folder path.</param>
/// <param name="Source">Where the folder came from.</param>
public sealed record DetectedFolder(string Path, DetectionSource Source);