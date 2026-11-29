namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// Why a Steam Web API call failed as a whole.
/// </summary>
public enum WorkshopApiErrorKind
{
    /// <summary>
    /// The request couldn't be sent or the connection failed.
    /// </summary>
    Network,

    /// <summary>
    /// Steam didn't answer within the timeout, also on the retry.
    /// </summary>
    Timeout,

    /// <summary>
    /// Steam answered with a non-success HTTP status.
    /// </summary>
    HttpStatus,

    /// <summary>
    /// The answer wasn't the JSON QMM expects, or Steam reported the whole request as failed.
    /// </summary>
    InvalidResponse,
}