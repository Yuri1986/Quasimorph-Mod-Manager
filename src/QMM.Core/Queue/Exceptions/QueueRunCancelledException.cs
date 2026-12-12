using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.Core.Queue.Exceptions;

/// <summary>
/// The <see cref="OperationCanceledException" /> of a cancelled <see cref="IDownloadQueueRunner.RunAsync" />. It holds
/// what the run did before the cancel, so the caller can still show the warnings and failures of the items it handled.
/// </summary>
public sealed class QueueRunCancelledException : OperationCanceledException
{
    private const string DefaultMessage = "The download queue was cancelled.";

    public QueueRunCancelledException()
        : this(DefaultMessage)
    {
    }

    public QueueRunCancelledException(string message)
        : base(message) => Result = QueueRunResult.Empty;

    public QueueRunCancelledException(string message, Exception innerException)
        : base(message, innerException) => Result = QueueRunResult.Empty;

    /// <summary>
    /// The cancellation <paramref name="innerException" />, with what the run did before it.
    /// </summary>
    public QueueRunCancelledException(QueueRunResult result, OperationCanceledException innerException)
        : base(
            DefaultMessage,
            innerException,
            (innerException ?? throw new ArgumentNullException(nameof(innerException))).CancellationToken)
    {
        ArgumentNullException.ThrowIfNull(result);
        Result = result;
    }

    /// <summary>
    /// What the run did before the cancel: the items installed (with their warnings), failed or left queued.
    /// </summary>
    public QueueRunResult Result { get; }
}