namespace QMM.Core.Http.Models;

/// <summary>
/// Names of the <see cref="HttpClient" /> instances registered with <see cref="IHttpClientFactory" />.
/// </summary>
public static class HttpClientNames
{
    /// <summary>
    /// The default client: QMM's <c>User-Agent</c>, used for the Steam Web API, GitHub and downloads.
    /// </summary>
    public const string Default = "QMM";
}