using Microsoft.Extensions.DependencyInjection;

using QMM.Core.DependencyInjection;
using QMM.Core.Http.Models;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Tests.Integration.Support.Services;

namespace QMM.Tests.Integration.WorkshopApi;

/// <summary>
/// The registered Workshop API client (real HTTP pipeline, User-Agent included) whose primary handler replays
/// the fixtures instead of going to the network.
/// </summary>
public abstract class ReplayTestBase : IDisposable
{
    private readonly ServiceProvider _services;

    protected ReplayTestBase()
    {
        var services = new ServiceCollection();
        services.AddQmmCore();
        services.AddQmmWorkshopApi();
        services.AddHttpClient(HttpClientNames.Default).ConfigurePrimaryHttpMessageHandler(() => Handler);
        _services = services.BuildServiceProvider(validateScopes: true);
    }

    protected SteamWebApiReplayHandler Handler { get; } = new();

    protected IWorkshopApiClient Client => _services.GetRequiredService<IWorkshopApiClient>();

    public void Dispose()
    {
        _services.Dispose();
        GC.SuppressFinalize(this);
    }
}