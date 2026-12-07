namespace QMM.Core.SelfRemoval.Exceptions;

/// <summary>
/// QMM's desktop entries are gone, but a file or folder the user asked to delete couldn't be deleted (or only
/// partly). The message names what remains, so the user can delete it.
/// </summary>
public sealed class QmmRemovalIncompleteException : IOException
{
    public QmmRemovalIncompleteException()
        : base("QMM was only partly removed.")
    {
    }

    public QmmRemovalIncompleteException(string message)
        : base(message)
    {
    }

    public QmmRemovalIncompleteException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}