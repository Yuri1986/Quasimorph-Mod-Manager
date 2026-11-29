namespace QMM.Core.SteamCmd.Exceptions;

/// <summary>
/// Thrown when the SteamCMD archive can't be extracted safely: unknown format, damaged, or an entry that would land
/// outside the SteamCMD folder.
/// </summary>
public sealed class SteamCmdArchiveException : Exception
{
    public SteamCmdArchiveException()
        : this("The SteamCMD archive couldn't be extracted.")
    {
    }

    public SteamCmdArchiveException(string message)
        : base(message)
    {
    }

    public SteamCmdArchiveException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}