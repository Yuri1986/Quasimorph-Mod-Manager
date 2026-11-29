namespace QMM.Core.GameLaunch.Exceptions;

/// <summary>
/// The game couldn't be started. The message is shown to the user.
/// </summary>
public sealed class GameLaunchException : Exception
{
    /// <summary>
    /// Creates the exception without a message.
    /// </summary>
    public GameLaunchException()
    {
    }

    /// <summary>
    /// Creates the exception with a message for the user.
    /// </summary>
    public GameLaunchException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Creates the exception with a message for the user and the underlying failure.
    /// </summary>
    public GameLaunchException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}