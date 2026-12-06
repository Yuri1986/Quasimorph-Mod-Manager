namespace QMM.Tests.Common.Http.Services;

/// <summary>
/// <see cref="IHttpClientFactory" /> whose clients all send through one <see cref="StubHttpMessageHandler" />.
/// </summary>
public sealed class StubHttpClientFactory : IHttpClientFactory
{
    private readonly StubHttpMessageHandler _handler;

    public StubHttpClientFactory(StubHttpMessageHandler handler)
    {
        _handler = handler;
    }

    /// <summary>
    /// The names passed to <see cref="CreateClient" />, in order.
    /// </summary>
    public List<string> CreatedNames { get; } = [];

    /// <inheritdoc />
    public HttpClient CreateClient(string name)
    {
        CreatedNames.Add(name);
        return new HttpClient(_handler, disposeHandler: false);
    }
}