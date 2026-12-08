using QMM.App.Library.ViewModels;
using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Library.WhenShowingModDetails;

/// <summary>
/// The details panel's Author line: the name, a link to the author's page when there is one, "Unknown" otherwise, and
/// "Looking up…" while the lookup runs.
/// </summary>
public class ForAuthor : ModDetailsTestBase
{
    private static readonly Uri Profile = new("https://steamcommunity.com/profiles/76561197960287930");

    [Test]
    public async Task AFoundAuthor_IsALinkToTheirPage()
    {
        Authors.Respond = (_, _) => Task.FromResult<ModAuthor?>(new ModAuthor("Rabscuttle", Profile));
        var details = CreateDetails();
        details.Show(AddRow(Fixture.Mod("W", "W", new WorkshopModSource(3348894966))));
        await details.AuthorLoading;

        await details.OpenAuthorPageCommand.ExecuteAsync(null);

        await Assert.That(details.AuthorText).IsEqualTo("Rabscuttle");
        await Assert.That(details.HasAuthorPage).IsTrue();
        await Assert.That(Pages.Opened).IsEquivalentTo([Profile]);
    }

    [Test]
    public async Task AnAuthorWithoutAPage_IsPlainText()
    {
        Authors.Respond = (_, _) => Task.FromResult<ModAuthor?>(new ModAuthor("Someone", null));
        var details = CreateDetails();
        details.Show(AddRow(Fixture.Mod("M", "M")));
        await details.AuthorLoading;

        await details.OpenAuthorPageCommand.ExecuteAsync(null);

        await Assert.That(details.AuthorText).IsEqualTo("Someone");
        await Assert.That(details.HasAuthorPage).IsFalse();
        await Assert.That(Pages.Opened).IsEmpty();
    }

    [Test]
    public async Task ASteamProfileWithoutAName_IsALinkNamedSteamProfile()
    {
        Authors.Respond = (_, _) => Task.FromResult<ModAuthor?>(new ModAuthor(null, Profile));
        var details = CreateDetails();
        details.Show(AddRow(Fixture.Mod("W", "W", new WorkshopModSource(3348894966))));
        await details.AuthorLoading;

        await Assert.That(details.AuthorText).IsEqualTo(ModDetailsViewModel.AuthorSteamProfileText);
        await Assert.That(details.AuthorPage).IsEqualTo(Profile);
    }

    [Test]
    public async Task NoAuthor_IsUnknown()
    {
        var details = CreateDetails();
        details.Show(AddRow(Fixture.Mod("M", "M")));
        await details.AuthorLoading;

        await Assert.That(details.AuthorText).IsEqualTo(ModDetailsViewModel.AuthorUnknownText);
        await Assert.That(details.HasAuthorPage).IsFalse();
    }

    [Test]
    public async Task WhileTheLookupRuns_ItSaysLookingUp()
    {
        var answer = new TaskCompletionSource<ModAuthor?>();
        Authors.Respond = (_, _) => answer.Task;
        var details = CreateDetails();
        details.Show(AddRow(Fixture.Mod("W", "W", new WorkshopModSource(3348894966))));

        await Assert.That(details.AuthorText).IsEqualTo(ModDetailsViewModel.AuthorLookingUpText);
        await Assert.That(details.HasAuthorPage).IsFalse();

        answer.SetResult(new ModAuthor("Rabscuttle", Profile));
        await details.AuthorLoading;
        await Assert.That(details.AuthorText).IsEqualTo("Rabscuttle");
    }

    [Test]
    public async Task AnAnswerForAModNoLongerSelected_IsDropped()
    {
        var first = new TaskCompletionSource<ModAuthor?>();
        Authors.Respond = (mod, token) => mod.Folder == "A"
            ? first.Task.WaitAsync(token)
            : Task.FromResult<ModAuthor?>(new ModAuthor("Bee", null));
        var details = CreateDetails();
        details.Show(AddRow(Fixture.Mod("A", "A")));
        var firstLoad = details.AuthorLoading;
        details.Show(AddRow(Fixture.Mod("B", "B")));
        await details.AuthorLoading;

        first.SetResult(new ModAuthor("Ay", Profile));
        await firstLoad;

        await Assert.That(details.AuthorText).IsEqualTo("Bee");
        await Assert.That(details.HasAuthorPage).IsFalse();
    }

    [Test]
    public async Task ARescanOfTheSameMod_KeepsTheAuthorUntilTheNewAnswer()
    {
        Authors.Respond = (_, _) => Task.FromResult<ModAuthor?>(new ModAuthor("Rabscuttle", Profile));
        var details = CreateDetails();
        var mod = Fixture.Mod("W", "W", new WorkshopModSource(3348894966));
        details.Show(AddRow(mod));
        await details.AuthorLoading;

        var answer = new TaskCompletionSource<ModAuthor?>();
        Authors.Respond = (_, _) => answer.Task;
        details.Show(AddRow(mod with { }));

        await Assert.That(details.AuthorText).IsEqualTo("Rabscuttle");
        await Assert.That(details.AuthorPage).IsEqualTo(Profile);
        answer.SetResult(new ModAuthor("Renamed", Profile));
        await details.AuthorLoading;
        await Assert.That(details.AuthorText).IsEqualTo("Renamed");
    }

    [Test]
    public async Task AFailedLookup_IsUnknown_AndNoSelectionClearsTheLine()
    {
        Authors.Respond = (_, _) => throw new InvalidOperationException("Broken resolver");
        var details = CreateDetails();
        details.Show(AddRow(Fixture.Mod("M", "M")));
        await details.AuthorLoading;

        await Assert.That(details.AuthorText).IsEqualTo(ModDetailsViewModel.AuthorUnknownText);

        details.Show(null);
        await Assert.That(details.AuthorText).IsEmpty();
        await Assert.That(details.AuthorPage).IsNull();
    }
}