namespace QMM.Core.SelfUpdate.Models;

/// <summary>
/// What "Update now" did.
/// </summary>
public enum SelfUpdateOutcome
{
    /// <summary>
    /// The update is downloaded and is applied when QMM exits, after which it starts again. The caller shuts QMM down.
    /// </summary>
    Restarting,

    /// <summary>
    /// The release page was opened in the browser; the user updates by hand. Nothing was changed.
    /// </summary>
    ReleasePageOpened,
}