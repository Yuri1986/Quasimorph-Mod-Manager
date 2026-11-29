namespace QMM.Core.Processes.Exceptions;

/// <summary>
/// Thrown when a child process can't be started, for example because the executable doesn't exist.
/// </summary>
public sealed class ProcessStartException : Exception
{
    public ProcessStartException()
        : this("The process couldn't be started.")
    {
    }

    public ProcessStartException(string message)
        : base(message)
    {
    }

    public ProcessStartException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}