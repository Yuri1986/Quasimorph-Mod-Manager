using QMM.App.Library.Services;
using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Authors.Services;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.Library.WhenLookingUpSortAuthors;

/// <summary>
/// Spec "Sorting the Inactive list": authors are looked up together and kept for the run; a failed lookup keeps the
/// fallback name and is tried again with the next lookup, when mods come into the list or the order is chosen again.
/// </summary>
public class ForAnswersAndFailures
{
    private readonly ScriptedModAuthorResolver _resolver = new();
    private readonly LibraryFixture _fixture = new();

    [Test]
    public async Task AnswersAreKeptByFolder_Trimmed_AndAskedOnlyOnce()
    {
        _resolver.Respond = (mod, _) => Task.FromResult<ModAuthor?>(mod.Folder == "A" ? new ModAuthor("  Ann ", null) : null);
        var names = new ModAuthorSortNames(_resolver);
        InstalledMod[] mods = [_fixture.Mod("A", "A"), _fixture.Mod("B", "B")];

        await names.LookUpAsync(names.TakeLookups(mods));

        await Assert.That(names.Names["A"]).IsEqualTo("Ann");
        await Assert.That(names.Names.ContainsKey("B")).IsFalse();
        await Assert.That(names.TakeLookups(mods)).IsEmpty();
    }

    [Test]
    public async Task AFailedLookup_KeepsTheFallbackName_AndWaitsForTheNextLookup()
    {
        _resolver.RespondWithLookup = (_, _) => Task.FromResult(new ModAuthorLookup(new ModAuthor("Manifest author", null), ModAuthorLookupStatus.Failed));
        var names = new ModAuthorSortNames(_resolver);
        InstalledMod[] mods = [_fixture.Mod("A", "A")];

        await names.LookUpAsync(names.TakeLookups(mods));

        await Assert.That(names.Names["A"]).IsEqualTo("Manifest author");
        await Assert.That(names.TakeLookups(mods)).IsEmpty();
        await Assert.That(names.TakeLookups([.. mods, _fixture.Mod("B", "B")]).Select(mod => mod.Folder)).IsEquivalentTo(["A", "B"]);
    }

    [Test]
    public async Task ForgettingFailures_AsksThemAgain()
    {
        _resolver.RespondWithLookup = (_, _) => Task.FromResult(new ModAuthorLookup(null, ModAuthorLookupStatus.Failed));
        var names = new ModAuthorSortNames(_resolver);
        InstalledMod[] mods = [_fixture.Mod("A", "A")];
        await names.LookUpAsync(names.TakeLookups(mods));

        names.ForgetFailures();

        await Assert.That(names.TakeLookups(mods).Select(mod => mod.Folder)).IsEquivalentTo(["A"]);
    }

    [Test]
    public async Task ALookupThatFailsAsAWhole_CountsEveryModAsFailed()
    {
        _resolver.RespondWithLookup = (_, _) => Task.FromException<ModAuthorLookup>(new InvalidOperationException("broken"));
        var names = new ModAuthorSortNames(_resolver);
        InstalledMod[] mods = [_fixture.Mod("A", "A")];

        await Assert.That(async () => await names.LookUpAsync(names.TakeLookups(mods))).Throws<InvalidOperationException>();

        await Assert.That(names.TakeLookups(mods)).IsEmpty();
    }
}