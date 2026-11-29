namespace QMM.Core.Trash.Exceptions;

/// <summary>
/// Neither the system trash nor the <c>&lt;AppData&gt;/trash</c> fallback could take the item. Nothing was deleted.
/// </summary>
public sealed class TrashFailedException : Exception
{
    public TrashFailedException()
    {
    }

    public TrashFailedException(string message)
        : base(message)
    {
    }

    public TrashFailedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}