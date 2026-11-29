namespace QMM.Core.Trash.Exceptions;

/// <summary>
/// A system trash couldn't take the item. The item is still where it was.
/// </summary>
public sealed class SystemTrashException : Exception
{
    public SystemTrashException()
    {
    }

    public SystemTrashException(string message)
        : base(message)
    {
    }

    public SystemTrashException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}