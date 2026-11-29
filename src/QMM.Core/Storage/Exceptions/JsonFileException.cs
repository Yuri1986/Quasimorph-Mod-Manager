namespace QMM.Core.Storage.Exceptions;

/// <summary>
/// Base class for errors about one of QMM's JSON files.
/// </summary>
public abstract class JsonFileException(string path, string message, Exception? innerException = null) : Exception(message, innerException)
{

    /// <summary>
    /// The file the error is about.
    /// </summary>
    public string Path { get; } = path;
}