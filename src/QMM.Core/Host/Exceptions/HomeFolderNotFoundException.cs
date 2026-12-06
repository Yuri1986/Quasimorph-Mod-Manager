namespace QMM.Core.Host.Exceptions;

/// <summary>
/// The OS doesn't report the user's home folder, so a folder derived from it can't be found.
/// </summary>
public sealed class HomeFolderNotFoundException : IOException
{
    public HomeFolderNotFoundException()
        : base("The home folder is unknown.")
    {
    }

    public HomeFolderNotFoundException(string message)
        : base(message)
    {
    }

    public HomeFolderNotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}