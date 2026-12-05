namespace QMM.Core.ModLists.Exceptions;

/// <summary>
/// A mod list file can't be read or written; the message says why in words for the user.
/// </summary>
public sealed class ModListFileException : Exception
{
    public ModListFileException()
    {
    }

    public ModListFileException(string message)
        : base(message)
    {
    }

    public ModListFileException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}