namespace QMM.App.SelfUpdate.Abstractions;

/// <summary>
/// Help → Check for QMM updates (spec "QMM self-update", Manual check). The startup check is the same workflow behind
/// <c>IStartupSelfUpdateCheck</c>.
/// </summary>
public interface ISelfUpdateWorkflow
{
    /// <summary>
    /// Checks and shows the prompt, or says "You're on the latest version (&lt;current&gt;)". Failures show an error
    /// dialog. Does nothing while another QMM update check runs.
    /// </summary>
    Task CheckAsync(CancellationToken cancellationToken = default);
}