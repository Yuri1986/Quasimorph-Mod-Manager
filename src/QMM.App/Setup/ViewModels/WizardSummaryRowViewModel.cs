using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

namespace QMM.App.Setup.ViewModels;

/// <summary>
/// One line of the wizard's Ready step: a value, its state, and Fix, which goes back to the step that sets it.
/// </summary>
public sealed class WizardSummaryRowViewModel
{
    /// <summary>
    /// Creates the line.
    /// </summary>
    /// <param name="id">The part of the automation ID after <c>Wizard.Summary.</c>.</param>
    /// <param name="label">The value's name.</param>
    /// <param name="value">The value, or what is missing.</param>
    /// <param name="isOk">Whether the value is set and valid.</param>
    /// <param name="isOptional">Whether Finish works without it (then a missing value is a warning, not an error).</param>
    /// <param name="fix">Goes back to the step that sets the value.</param>
    public WizardSummaryRowViewModel(string id, string label, string value, bool isOk, bool isOptional, Action fix)
    {
        ArgumentNullException.ThrowIfNull(fix);
        AutomationId = $"Wizard.Summary.{id}";
        Label = label;
        Value = value;
        IsOk = isOk;
        IsWarning = !isOk && isOptional;
        IsInvalid = !isOk && !isOptional;
        FixCommand = new RelayCommand(fix);
    }

    /// <summary>
    /// The automation ID of the line.
    /// </summary>
    public string AutomationId { get; }

    /// <summary>
    /// The value's name.
    /// </summary>
    public string Label { get; }

    /// <summary>
    /// The value, or what is missing.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Whether the value is set and valid.
    /// </summary>
    public bool IsOk { get; }

    /// <summary>
    /// Whether an optional value is missing.
    /// </summary>
    public bool IsWarning { get; }

    /// <summary>
    /// Whether a value Finish needs is missing.
    /// </summary>
    public bool IsInvalid { get; }

    /// <summary>
    /// ✓, ⚠ or ✗.
    /// </summary>
    public string Symbol => IsOk ? "✓" : IsWarning ? "⚠" : "✗";

    /// <summary>
    /// Whether Fix is shown.
    /// </summary>
    public bool CanFix => !IsOk;

    /// <summary>
    /// Goes back to the step that sets the value.
    /// </summary>
    public ICommand FixCommand { get; }
}