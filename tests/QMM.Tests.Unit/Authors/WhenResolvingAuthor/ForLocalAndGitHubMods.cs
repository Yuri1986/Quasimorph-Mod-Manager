using NSubstitute;

using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Authors.WhenResolvingAuthor;

/// <summary>
/// A GitHub mod's author is the repository owner; an archive or folder mod's is its manifest's optional <c>Author</c>
/// and <c>AuthorUrl</c>, and unknown without them. None of them asks Steam.
/// </summary>
public class ForLocalAndGitHubMods : AuthorResolverTestBase
{
    [Test]
    public async Task AGitHubMod_IsCreditedToTheRepositoryOwner()
    {
        var source = new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "*.zip", "v1.0.0", null, IncludePrerelease: false);

        var author = (await CreateResolver().ResolveAsync(Fixture.Mod("QM_SortToTabs", "QM_SortToTabs", source))).Author;

        await Assert.That(author).IsEqualTo(new ModAuthor("NBKRedSpy", new Uri("https://github.com/NBKRedSpy")));
        await Workshop.DidNotReceiveWithAnyArgs().GetDetailsAsync(default!, default);
    }

    [Test]
    public async Task AnArchiveMod_UsesItsManifestsAuthorAndAddress()
    {
        var mod = WithAuthor(
            Fixture.Mod("ShowHunger", "ShowHunger", new ArchiveModSource("ShowHunger.zip", "ab", DateTimeOffset.UnixEpoch)),
            "Someone",
            new Uri("https://example.com/someone"));

        var author = (await CreateResolver().ResolveAsync(mod)).Author;

        await Assert.That(author).IsEqualTo(new ModAuthor("Someone", new Uri("https://example.com/someone")));
    }

    [Test]
    public async Task AFolderMod_WithOnlyAnAuthorName_HasNoLink()
    {
        var author = (await CreateResolver().ResolveAsync(WithAuthor(Fixture.Mod("ShowHunger", "ShowHunger"), "Someone", null))).Author;

        await Assert.That(author).IsEqualTo(new ModAuthor("Someone", null));
    }

    [Test]
    public async Task AModWithoutAuthorInItsManifest_OrWithoutAManifest_IsUnknown()
    {
        var resolver = CreateResolver();

        await Assert.That((await resolver.ResolveAsync(Fixture.Mod("ShowHunger", "ShowHunger"))).Author).IsNull();
        await Assert.That((await resolver.ResolveAsync(Fixture.WithoutManifest("Broken"))).Author).IsNull();
        await Workshop.DidNotReceiveWithAnyArgs().GetDetailsAsync(default!, default);
    }

    private static InstalledMod WithAuthor(InstalledMod mod, string author, Uri? address) =>
        mod with { Manifest = mod.Manifest with { Manifest = mod.Manifest.Manifest! with { Author = author, AuthorUrl = address } } };
}