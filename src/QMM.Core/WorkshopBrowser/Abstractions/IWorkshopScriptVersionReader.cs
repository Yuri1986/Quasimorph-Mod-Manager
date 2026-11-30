namespace QMM.Core.WorkshopBrowser.Abstractions;

/// <summary>
/// Reads the version a Workshop page script declares on its first line, <c>// qmm-workshop-script: N</c> (spec
/// "In-page badges"). It decides whether an <c>&lt;AppData&gt;/workshop.js</c> copy is newer than the bundled script.
/// </summary>
public interface IWorkshopScriptVersionReader
{
    /// <summary>
    /// Reads the script's version.
    /// </summary>
    /// <param name="script">The script's text.</param>
    /// <returns>The version (0 or more), or <see langword="null" /> when the first line isn't a version comment.</returns>
    int? ReadVersion(string script);
}