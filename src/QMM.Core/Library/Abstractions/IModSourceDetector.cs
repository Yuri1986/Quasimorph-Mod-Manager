using QMM.Core.Library.Models;

namespace QMM.Core.Library.Abstractions;

/// <summary>
/// Works out an installed mod's source (spec: "Library view", Workshop ID detection).
/// </summary>
public interface IModSourceDetector
{
    /// <summary>
    /// Returns the Workshop ID at the start of <paramref name="folder" /> when it matches <c>^([0-9]{6,12})( |$)</c>
    /// (<c>"&lt;id&gt; &lt;Title&gt;"</c> or a plain <c>"&lt;id&gt;"</c>); otherwise <see langword="null" />.
    /// </summary>
    ulong? GetWorkshopIdFromFolderName(string folder);

    /// <summary>
    /// Returns what follows the Workshop ID at the start of <paramref name="folder" /> (the title of
    /// <c>"&lt;id&gt; &lt;Title&gt;"</c>, trimmed; empty for a plain <c>"&lt;id&gt;"</c>), or <see langword="null" />
    /// when the folder name doesn't start with an ID (see <see cref="GetWorkshopIdFromFolderName" />).
    /// </summary>
    string? GetTitleFromFolderName(string folder);

    /// <summary>
    /// Returns the source recorded in <paramref name="state" /> when there is one; otherwise a Workshop source when
    /// the folder name starts with an ID; otherwise <see cref="ManualModSource" />.
    /// </summary>
    ModSource Detect(string folder, ModStateEntry? state);
}