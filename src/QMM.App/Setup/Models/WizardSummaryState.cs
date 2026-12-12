namespace QMM.App.Setup.Models;

/// <summary>
/// The state of one line of the wizard's Ready step.
/// </summary>
public enum WizardSummaryState
{
    /// <summary>
    /// The value is set and valid.
    /// </summary>
    Ok,

    /// <summary>
    /// An optional value is missing: Finish still works.
    /// </summary>
    Warning,

    /// <summary>
    /// A value Finish needs is missing or invalid.
    /// </summary>
    Invalid,
}