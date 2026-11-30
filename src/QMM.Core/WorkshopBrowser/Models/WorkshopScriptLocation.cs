namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// Where <c>Assets/workshop.js</c> is (next to the QMM executable in a release), registered by the composition root.
/// </summary>
/// <param name="Path">The script file's full path.</param>
public sealed record WorkshopScriptLocation(string Path);