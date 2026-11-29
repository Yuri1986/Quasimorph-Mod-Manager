namespace QMM.App.Operations.Abstractions;

/// <summary>
/// Keeps the setup banner and the ⚠ markers in line with the settings: recomputed at start and whenever the settings
/// change.
/// </summary>
public interface ISetupStatusMonitor
{
    /// <summary>
    /// Computes the banner and markers now, then follows settings changes until disposed. Call it once, on the UI
    /// thread.
    /// </summary>
    void Start();

    /// <summary>
    /// Computes the banner and markers now. Call it on the UI thread.
    /// </summary>
    void Refresh();
}