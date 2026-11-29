namespace QMM.Core.Queue.Models;

/// <summary>
/// Something the user asked to queue that wasn't queued, with the reason in plain words.
/// </summary>
/// <param name="Text">What the user typed, or the Workshop ID.</param>
/// <param name="Reason">Why it wasn't queued.</param>
public sealed record RejectedInput(string Text, string Reason);