namespace QMM.Core.Installation.Exceptions;

/// <summary>
/// A mod couldn't be installed. The message says why in plain words; the mods folder is as it was.
/// </summary>
public sealed class ModInstallException : Exception
{
    public ModInstallException()
    {
    }

    public ModInstallException(string message)
        : base(message)
    {
    }

    public ModInstallException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}