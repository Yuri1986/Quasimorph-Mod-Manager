namespace QMM.App.WorkshopBrowser.Models;

/// <summary>
/// A message a page posted through <c>invokeCSharpAction</c>.
/// </summary>
public sealed class WorkshopWebMessageEventArgs(string? body) : EventArgs
{
    /// <summary>
    /// The message text (untrusted page content).
    /// </summary>
    public string? Body { get; } = body;
}