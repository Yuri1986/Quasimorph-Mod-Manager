namespace QMM.App.Operations.Models;

/// <summary>
/// Whether the operation guard lets an operation start.
/// </summary>
public enum GuardDecision
{
    /// <summary>
    /// Every requirement is met: start the operation.
    /// </summary>
    Proceed,

    /// <summary>
    /// A requirement isn't met and the user was told why: don't start the operation, and change nothing.
    /// </summary>
    Refused,
}