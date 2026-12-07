namespace QMM.App.Operations.Abstractions;

/// <summary>
/// Keeps the setup banner and the ⚠ markers in line with the settings: recomputed at start and whenever the settings
/// change.
/// </summary>
public interface ISetupStatusMonitor
{
    /// <summary>
    /// Starts computing the banner and markers (the validation runs on the thread pool), then follows settings changes
    /// until disposed. Call it once, on the UI thread.
    /// </summary>
    void Start();
}