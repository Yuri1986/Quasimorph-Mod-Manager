namespace QMM.Tests.Common.Http.Services;

/// <summary>
/// <see cref="IHttpClientFactory" /> whose clients all send through one <see cref="StubHttpMessageHandler" />.
/// </summary>
public sealed class StubHttpClientFactory(StubHttpMessageHandler handler) : IHttpClientFactory
{
    /// <summary>
    /// The names passed to <see cref="CreateClient" />, in order.
    /// </summary>
    public List<string> CreatedNames { get; } = [];

    /// <inheritdoc />
    public HttpClient CreateClient(string name)
    {
        CreatedNames.Add(name);
        return new HttpClient(handler, disposeHandler: false);
    }
}