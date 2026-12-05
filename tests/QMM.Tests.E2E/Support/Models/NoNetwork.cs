namespace QMM.Tests.E2E.Support.Models;

/// <summary>
/// The environment that cuts QMM off the network: .NET's HttpClient (and SteamCMD's) proxy is a port nothing listens on.
/// </summary>
public static class NoNetwork
{
    /// <summary>
    /// Port 9 (discard) on the loopback address, closed on the runners and in containers.
    /// </summary>
    public const string ClosedProxy = "http://127.0.0.1:9";

    /// <summary>
    /// The variables to set, and <c>NO_PROXY</c> emptied so no host bypasses the proxy.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Environment { get; } = new Dictionary<string, string>
    {
        ["HTTPS_PROXY"] = ClosedProxy,
        ["HTTP_PROXY"] = ClosedProxy,
        ["https_proxy"] = ClosedProxy,
        ["http_proxy"] = ClosedProxy,
        ["NO_PROXY"] = string.Empty,
        ["no_proxy"] = string.Empty,
    };
}