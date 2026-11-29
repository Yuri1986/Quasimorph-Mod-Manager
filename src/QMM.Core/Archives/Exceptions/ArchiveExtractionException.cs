namespace QMM.Core.Archives.Exceptions;

/// <summary>
/// An archive couldn't be extracted: unsupported, unreadable, unsafe or too big. The message says why in plain words.
/// </summary>
public sealed class ArchiveExtractionException : Exception
{
    public ArchiveExtractionException()
    {
    }

    public ArchiveExtractionException(string message)
        : base(message)
    {
    }

    public ArchiveExtractionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}