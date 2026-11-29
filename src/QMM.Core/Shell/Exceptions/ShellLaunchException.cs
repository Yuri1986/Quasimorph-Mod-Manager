namespace QMM.Core.Shell.Exceptions;

/// <summary>
/// The OS couldn't open a folder or URL.
/// </summary>
public sealed class ShellLaunchException : Exception
{
    public ShellLaunchException()
    {
    }

    public ShellLaunchException(string message)
        : base(message)
    {
    }

    public ShellLaunchException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}