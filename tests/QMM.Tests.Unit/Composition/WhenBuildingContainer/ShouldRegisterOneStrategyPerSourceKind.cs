using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Authors.Abstractions;
using QMM.Core.Authors.Services;
using QMM.Core.DependencyInjection;
using QMM.Core.ModBackups.Abstractions;
using QMM.Core.ModBackups.Services;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Services;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldRegisterOneStrategyPerSourceKind : ContainerTestBase
{
    [Test]
    public async Task TheWorkshopOneFirst_ThenTheGitHubOne()
    {
        using var services = Build();

        await Assert.That(TypesOf(services.GetServices<IModSourceUpdateChecker>()))
            .IsEquivalentTo([typeof(WorkshopUpdateChecker), typeof(GitHubUpdateChecker)], CollectionOrdering.Matching);
        await Assert.That(TypesOf(services.GetServices<IModSourceUpdater>()))
            .IsEquivalentTo([typeof(WorkshopModUpdater), typeof(GitHubModUpdater)], CollectionOrdering.Matching);
        await Assert.That(TypesOf(services.GetServices<IModSourceAuthorResolver>()))
            .IsEquivalentTo([typeof(WorkshopAuthorResolver), typeof(GitHubAuthorResolver)], CollectionOrdering.Matching);
        await Assert.That(TypesOf(services.GetServices<IModSourceRestorer>()))
            .IsEquivalentTo([typeof(WorkshopSourceRestorer), typeof(GitHubSourceRestorer)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task EvenWhenTheRegistrationRunsTwice()
    {
        var services = new ServiceCollection();
        services.AddQmmModUpdates().AddQmmModUpdates();
        services.AddQmmAuthors().AddQmmAuthors();
        services.AddQmmBackup().AddQmmBackup();

        await Assert.That(Count<IModSourceUpdateChecker>(services)).IsEqualTo(2);
        await Assert.That(Count<IModSourceUpdater>(services)).IsEqualTo(2);
        await Assert.That(Count<IModSourceAuthorResolver>(services)).IsEqualTo(2);
        await Assert.That(Count<IModSourceRestorer>(services)).IsEqualTo(2);
    }

    private static Type[] TypesOf<T>(IEnumerable<T> strategies) =>
        [.. strategies.Select(strategy => strategy!.GetType())];

    private static int Count<T>(ServiceCollection services) =>
        services.Count(descriptor => descriptor.ServiceType == typeof(T));
}