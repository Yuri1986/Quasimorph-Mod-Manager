namespace QMM.App.SelfUpdate.Abstractions;

/// <summary>
/// "Updated to &lt;version&gt;", shown once after Velopack restarted QMM with a new version (spec "QMM self-update").
/// </summary>
public interface IUpdatedToNotice
{
    /// <summary>
    /// Shows the notice when this run follows an update; otherwise does nothing.
    /// </summary>
    Task ShowAsync();
}