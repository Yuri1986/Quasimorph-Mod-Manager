namespace QMM.App.SelfRemoval.Abstractions;

/// <summary>
/// More → "Remove QMM from this computer…": asks, removes, and closes QMM.
/// </summary>
public interface IQmmRemovalWorkflow
{
    /// <summary>
    /// Runs the removal for the running copy. Returns when the user cancelled, a problem was shown, or QMM is closing.
    /// </summary>
    Task RunAsync();
}