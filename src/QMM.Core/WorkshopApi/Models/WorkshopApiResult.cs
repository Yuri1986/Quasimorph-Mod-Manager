using System.Diagnostics.CodeAnalysis;

namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// The outcome of a Steam Web API call: a value or an error, never both.
/// </summary>
public sealed class WorkshopApiResult<T>
    where T : class
{
    /// <summary>
    /// A successful call.
    /// </summary>
    public WorkshopApiResult(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Value = value;
    }

    /// <summary>
    /// A failed call.
    /// </summary>
    public WorkshopApiResult(WorkshopApiError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        Error = error;
    }

    /// <summary>
    /// The value, when the call succeeded.
    /// </summary>
    public T? Value { get; }

    /// <summary>
    /// The error, when the call failed.
    /// </summary>
    public WorkshopApiError? Error { get; }

    /// <summary>
    /// Whether the call succeeded.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;
}