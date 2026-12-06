using CommunityToolkit.Mvvm.ComponentModel;

using QMM.App.Setup.Models;

namespace QMM.App.Setup.ViewModels;

/// <summary>
/// One entry of the wizard's step list: its number, or ✓ once it is passed and complete, or ! when it was passed with
/// something missing.
/// </summary>
public sealed partial class WizardStepViewModel : ObservableObject
{
    public WizardStepViewModel(WizardStep step, string label)
    {
        ArgumentNullException.ThrowIfNull(label);
        Step = step;
        Label = label;
    }

    /// <summary>
    /// The step.
    /// </summary>
    public WizardStep Step { get; }

    /// <summary>
    /// The name shown.
    /// </summary>
    public string Label { get; }

    /// <summary>
    /// The automation ID of the entry.
    /// </summary>
    public string AutomationId => $"Wizard.Step.{Step}";

    /// <summary>
    /// Whether this is the step shown now.
    /// </summary>
    [ObservableProperty]
    public partial bool IsCurrent { get; private set; }

    /// <summary>
    /// Whether the step is passed and complete.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Mark))]
    public partial bool IsDone { get; private set; }

    /// <summary>
    /// Whether the step is passed with something missing.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Mark))]
    public partial bool HasProblem { get; private set; }

    /// <summary>
    /// The mark in the step's circle.
    /// </summary>
    public string Mark => IsDone ? "✓" : HasProblem ? "!" : ((int)Step + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Updates the entry for the step shown now and whether the step's values are complete.
    /// </summary>
    public void Update(WizardStep current, bool complete)
    {
        IsCurrent = current == Step;
        var passed = Step < current;
        IsDone = passed && complete;
        HasProblem = passed && !complete;
    }
}