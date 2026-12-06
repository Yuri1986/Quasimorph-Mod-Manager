namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// What the Workshop browser's web view engine is called on the running OS. QMM.Platform registers the running OS's
/// value as an instance.
/// </summary>
/// <param name="MissingEngineHint">
/// What to install when no web view engine is found (spec "Required items and Linux": the browser window explains
/// which packages to install).
/// </param>
public sealed record WebViewEnginePlatform(string MissingEngineHint);