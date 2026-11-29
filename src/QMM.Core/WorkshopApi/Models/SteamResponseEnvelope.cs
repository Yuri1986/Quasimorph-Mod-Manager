using System.Text.Json.Serialization;

namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// The <c>{"response": ...}</c> wrapper around every Steam Web API answer.
/// </summary>
public sealed class SteamResponseEnvelope<T>
    where T : class
{
    /// <summary>
    /// The answer itself.
    /// </summary>
    [JsonPropertyName("response")]
    public T? Response { get; init; }
}