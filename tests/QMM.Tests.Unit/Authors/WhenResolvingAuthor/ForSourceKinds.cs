using NSubstitute;

using QMM.Core.Authors.Abstractions;
using QMM.Core.Authors.Models;
using QMM.Core.Authors.Services;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.Authors.WhenResolvingAuthor;

/// <summary>
/// The resolver over scripted per-kind resolvers.
/// </summary>
public class ForSourceKinds
{
    private static readonly ModAuthor Owner = new("Owner", null);

    private readonly LibraryFixture _fixture = new();
    private readonly IModSourceAuthorResolver _first = Substitute.For<IModSourceAuthorResolver>();
    private readonly IModSourceAuthorResolver _second = Substitute.For<IModSourceAuthorResolver>();
    private readonly ModAuthorResolver _resolver;

    public ForSourceKinds()
    {
        _resolver = new ModAuthorResolver([_first, _second]);
    }

    private InstalledMod Mod(string folder)
    {
        var mod = _fixture.Mod(folder, folder);
        return mod with { Manifest = mod.Manifest with { Manifest = mod.Manifest.Manifest! with { Author = $"{folder} manifest" } } };
    }

    private static void Answers(IModSourceAuthorResolver resolver, params ModAuthorLookup?[] lookups) =>
        resolver.ResolveAllAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<ModAuthorLookup?>>(lookups));

    [Test]
    public async Task EachMod_GetsTheAnswerOfTheKindThatAnswersForIt()
    {
        Answers(_first, new ModAuthorLookup(Owner, ModAuthorLookupStatus.Answered), null);
        Answers(_second, null, new ModAuthorLookup(Owner with { Name = "Other" }, ModAuthorLookupStatus.Failed));

        var lookups = await _resolver.ResolveAllAsync([Mod("A"), Mod("B")]);

        await Assert.That(lookups).IsEquivalentTo([
            new ModAuthorLookup(Owner, ModAuthorLookupStatus.Answered),
            new ModAuthorLookup(Owner with { Name = "Other" }, ModAuthorLookupStatus.Failed),
        ]);
    }

    [Test]
    public async Task AModNoKindAnswersFor_OrAnAnswerWithoutAnAuthor_GetsTheManifestsAuthor_KeepingTheStatus()
    {
        Answers(_first, null, new ModAuthorLookup(null, ModAuthorLookupStatus.Failed));
        Answers(_second, null, null);

        var lookups = await _resolver.ResolveAllAsync([Mod("A"), Mod("B")]);

        await Assert.That(lookups).IsEquivalentTo([
            new ModAuthorLookup(new ModAuthor("A manifest", null), ModAuthorLookupStatus.Answered),
            new ModAuthorLookup(new ModAuthor("B manifest", null), ModAuthorLookupStatus.Failed),
        ]);
    }
}