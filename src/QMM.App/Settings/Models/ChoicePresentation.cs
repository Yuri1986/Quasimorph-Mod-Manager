namespace QMM.App.Settings.Models;

/// <summary>
/// How a setting with a fixed set of values is shown.
/// </summary>
public enum ChoicePresentation
{
    /// <summary>
    /// A drop-down.
    /// </summary>
    List,

    /// <summary>
    /// A row of joined buttons, one per value (Theme).
    /// </summary>
    Segmented,

    /// <summary>
    /// A row of colour swatches with their names (Accent colour).
    /// </summary>
    Swatches,
}