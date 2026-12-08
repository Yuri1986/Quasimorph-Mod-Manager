namespace QMM.Core.ModBackups.Exceptions;

/// <summary>
/// A mod couldn't be backed up. The message says why in plain words; no backup file was left behind.
/// </summary>
public sealed class ModBackupException : Exception
{
    public ModBackupException()
    {
    }

    public ModBackupException(string message)
        : base(message)
    {
    }

    public ModBackupException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}