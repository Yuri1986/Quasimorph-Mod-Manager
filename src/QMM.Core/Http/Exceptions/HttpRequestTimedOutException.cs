namespace QMM.Core.Http.Exceptions;

/// <summary>
/// A request run through <see cref="Abstractions.IHttpRequestTimeout" /> took longer than its timeout. Thrown instead
/// of the <see cref="OperationCanceledException" />, so callers can tell a timeout from their own cancellation; each
/// caller turns it into its own message.
/// </summary>
public sealed class HttpRequestTimedOutException : Exception
{
    /// <summary>
    /// Creates the exception without a message.
    /// </summary>
    public HttpRequestTimedOutException()
    {
    }

    /// <summary>
    /// Creates the exception with <paramref name="message" />.
    /// </summary>
    public HttpRequestTimedOutException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Creates the exception with <paramref name="message" /> and its cause.
    /// </summary>
    public HttpRequestTimedOutException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Creates the exception for a request that ran longer than <paramref name="timeout" />.
    /// </summary>
    public HttpRequestTimedOutException(TimeSpan timeout, Exception innerException)
        : base($"The request didn't finish within {timeout}.", innerException)
    {
        Timeout = timeout;
    }

    /// <summary>
    /// The timeout that ran out.
    /// </summary>
    public TimeSpan Timeout { get; }
}