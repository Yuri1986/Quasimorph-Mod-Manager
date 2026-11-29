namespace QMM.Core.Settings.Models;

/// <summary>
/// How QMM names the folder of a newly installed mod.
/// </summary>
public enum ModFolderNaming
{
    /// <summary>
    /// <c>"&lt;id&gt; &lt;Title&gt;"</c>.
    /// </summary>
    IdAndTitle,

    /// <summary>
    /// <c>"&lt;id&gt;"</c>.
    /// </summary>
    IdOnly,
}