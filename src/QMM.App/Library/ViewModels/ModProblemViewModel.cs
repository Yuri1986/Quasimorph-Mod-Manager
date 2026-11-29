using QMM.Core.Library.Models;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// One entry of the Problems panel.
/// </summary>
/// <param name="Problem">The detected problem.</param>
/// <param name="Text">What is wrong, in one sentence.</param>
/// <param name="KeepOptions">For a duplicate, one "Keep" button per folder; otherwise empty.</param>
public sealed record ModProblemViewModel(
    ModProblem Problem,
    string Text,
    IReadOnlyList<KeepOneOptionViewModel> KeepOptions)
{
    /// <summary>
    /// Whether the entry offers "keep one".
    /// </summary>
    public bool HasKeepOptions => KeepOptions.Count > 0;
}