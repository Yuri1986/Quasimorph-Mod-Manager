namespace QMM.Core.GitHub.Exceptions;

/// <summary>
/// A release file couldn't be downloaded; the message is meant for the user.
/// </summary>
public sealed class GitHubDownloadException : Exception
{
    /// <summary>
    /// Creates the exception without a message.
    /// </summary>
    public GitHubDownloadException()
    {
    }

    /// <summary>
    /// Creates the exception with <paramref name="message" />.
    /// </summary>
    public GitHubDownloadException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Creates the exception with <paramref name="message" /> and its cause.
    /// </summary>
    public GitHubDownloadException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
