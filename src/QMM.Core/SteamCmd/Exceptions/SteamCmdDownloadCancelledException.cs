using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Exceptions;

/// <summary>
/// The <see cref="OperationCanceledException" /> of a cancelled <see cref="ISteamCmdClient.DownloadAsync" />. It names
/// the items SteamCMD had already downloaded (in earlier runs, or earlier in the run that was stopped), so the caller can
/// delete their copies.
/// </summary>
public sealed class SteamCmdDownloadCancelledException : OperationCanceledException
{
    private const string DefaultMessage = "The SteamCMD download was cancelled.";

    public SteamCmdDownloadCancelledException()
        : this(DefaultMessage)
    {
    }

    public SteamCmdDownloadCancelledException(string message)
        : base(message) => Downloaded = [];

    public SteamCmdDownloadCancelledException(string message, Exception innerException)
        : base(message, innerException) => Downloaded = [];

    /// <summary>
    /// The cancellation <paramref name="innerException" />, with the items already downloaded.
    /// </summary>
    public SteamCmdDownloadCancelledException(
        IReadOnlyList<SteamCmdItemDownloaded> downloaded,
        OperationCanceledException innerException)
        : base(
            DefaultMessage,
            innerException,
            (innerException ?? throw new ArgumentNullException(nameof(innerException))).CancellationToken)
    {
        ArgumentNullException.ThrowIfNull(downloaded);
        Downloaded = downloaded;
    }

    /// <summary>
    /// The items SteamCMD reported as downloaded before the cancel, each with its folder, in the order requested.
    /// </summary>
    public IReadOnlyList<SteamCmdItemDownloaded> Downloaded { get; }
}