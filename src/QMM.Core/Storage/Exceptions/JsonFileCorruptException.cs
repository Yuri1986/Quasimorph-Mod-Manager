namespace QMM.Core.Storage.Exceptions;

/// <summary>
/// Thrown when one of QMM's JSON files can't be read. The file has been moved to <see cref="BackupPath" /> so it
/// isn't overwritten.
/// </summary>
public sealed class JsonFileCorruptException : JsonFileException
{

    public JsonFileCorruptException(string path, string backupPath, string reason, Exception? innerException = null)
        : base(path, $"{path} is not a valid QMM file ({reason}). It was moved to {backupPath}.", innerException)
    {
        ArgumentNullException.ThrowIfNull(backupPath);
        ArgumentNullException.ThrowIfNull(reason);
        BackupPath = backupPath;
        Reason = reason;
    }

    /// <summary>
    /// Where the unreadable file was moved.
    /// </summary>
    public string BackupPath { get; }

    /// <summary>
    /// Why the file couldn't be read.
    /// </summary>
    public string Reason { get; }
}