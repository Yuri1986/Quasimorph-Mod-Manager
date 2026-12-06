namespace QMM.App.WorkshopBrowser.Models;

/// <summary>
/// A message a page posted through <c>invokeCSharpAction</c>.
/// </summary>
public sealed class WorkshopWebMessageEventArgs : EventArgs
{
    public WorkshopWebMessageEventArgs(string? body)
    {
        Body = body;
    }

    /// <summary>
    /// The message text (untrusted page content).
    /// </summary>
    public string? Body { get; }
}