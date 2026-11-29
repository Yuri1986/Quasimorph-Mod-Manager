using CommunityToolkit.Mvvm.ComponentModel;

using QMM.Core.Operations.Models;

namespace QMM.App.Operations.ViewModels;

/// <summary>
/// The ⚠ marker of the commands that run one operation: shown, with a tooltip naming the invalid settings, while any
/// setting the operation needs is invalid. The commands stay enabled, so a click still explains the problem.
/// </summary>
/// <param name="operation">The operation.</param>
public sealed class OperationMarkerViewModel(Operation operation) : ObservableObject
{
    /// <summary>
    /// The operation.
    /// </summary>
    public Operation Operation { get; } = operation;

    /// <summary>
    /// Whether the marker is shown.
    /// </summary>
    public bool HasWarning => ToolTip is not null;

    /// <summary>
    /// The tooltip: "Setup needed:" and one reason per line; <see langword="null" /> without a warning.
    /// </summary>
    public string? ToolTip
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasWarning));
            }
        }
    }

    /// <summary>
    /// Shows the marker for <paramref name="reasons" />, or hides it when there are none. Call it on the UI thread.
    /// </summary>
    public void Update(IReadOnlyCollection<string> reasons)
    {
        ArgumentNullException.ThrowIfNull(reasons);
        ToolTip = reasons.Count == 0 ? null : string.Join(Environment.NewLine, ["Setup needed:", .. reasons]);
    }
}