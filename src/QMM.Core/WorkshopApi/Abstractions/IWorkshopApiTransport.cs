using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.WorkshopApi.Abstractions;

/// <summary>
/// Sends one form-encoded POST to a Steam Web API method, with a timeout and one retry, and parses the JSON answer.
/// </summary>
public interface IWorkshopApiTransport
{
    /// <summary>
    /// Posts <paramref name="form" /> to <paramref name="path" /> (relative to <see cref="WorkshopApiOptions.BaseAddress" />)
    /// and deserializes the body as <typeparamref name="TResponse" />.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<WorkshopApiResult<TResponse>> PostAsync<TResponse>(
        string path,
        IReadOnlyList<KeyValuePair<string, string>> form,
        CancellationToken cancellationToken)
        where TResponse : class;
}