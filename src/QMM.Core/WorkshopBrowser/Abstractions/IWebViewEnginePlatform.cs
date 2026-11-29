namespace QMM.Core.WorkshopBrowser.Abstractions;

/// <summary>
/// What the Workshop browser's web view engine is called on the running OS. One implementation per OS in QMM.Platform.
/// </summary>
public interface IWebViewEnginePlatform
{
    /// <summary>
    /// What to install when no web view engine is found (spec "Required items and Linux": the browser window explains
    /// which packages to install).
    /// </summary>
    string MissingEngineHint { get; }
}