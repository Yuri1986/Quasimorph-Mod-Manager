using System.Text.Json.Serialization;

namespace QMM.Core.Settings.Models;

/// <summary>
/// The main window's pane sizes as the user last dragged them, kept as <c>paneLayout</c> in <c>settings.json</c>. Not
/// a setting: it isn't in the Settings window or <c>QmmSettings</c>. Each value is a share between 0 and 1, so the
/// panes keep their proportions when the window is resized or maximized.
/// </summary>
public sealed record PaneLayout
{
    /// <summary>
    /// The details panel's share of the width the details panel and the two lists take together.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? DetailsShare { get; init; }

    /// <summary>
    /// The Inactive list's share of the width the Inactive and Active lists take together.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? InactiveShare { get; init; }
}