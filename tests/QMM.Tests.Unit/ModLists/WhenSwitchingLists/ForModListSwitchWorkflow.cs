using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Library.Abstractions;
using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.Models;
using QMM.App.ModLists.Services;
using QMM.Core.Library.Models;
using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;
using QMM.Tests.Common.Dialogs.Services;

namespace QMM.Tests.Unit.ModLists.WhenSwitchingLists;

/// <summary>
/// Spec "Mod lists": which list is current and may be changed, and loading a list through the after-save sync. The
/// menu tests in WhenUsingModListMenu and WhenManagingLists run the workflows over a real library.
/// </summary>
public class ForModListSwitchWorkflow
{
    private static readonly ModList Default = new("Default", [new ModListEntry("A")]);
    private static readonly ModList Mine = new("Mine", [new ModListEntry("A")]);

    private readonly IModListSession _session = Substitute.For<IModListSession>();
    private readonly IMissingModsOffer _offer = Substitute.For<IMissingModsOffer>();
    private readonly ICurrentListSync _sync = Substitute.For<ICurrentListSync>();
    private readonly ILibraryState _library = Substitute.For<ILibraryState>();
    private readonly ILibraryCommands _commands = Substitute.For<ILibraryCommands>();
    private readonly RecordingDialogService _dialogs = new();

    public ForModListSwitchWorkflow()
    {
        _session.Find("Default").Returns(Default);
        _session.Find("Mine").Returns(Mine);
        _session.IsProtected("Default").Returns(true);
        _library.InstalledMods.Returns([]);
        _commands.StageActiveOrderAsync(Arg.Any<IReadOnlyList<string>>()).Returns(true);
        _offer.OfferAsync(Arg.Any<ModList>(), Arg.Any<IReadOnlyList<InstalledMod>>())
            .Returns(new MissingModsAnswer(MissingModsChoice.NothingMissing, []));
    }

    private ModListSwitchWorkflow Workflow() =>
        new(
            _session,
            new ModListComposer(),
            Substitute.For<IModListFileTransfer>(),
            _offer,
            _sync,
            _library,
            _commands,
            _dialogs,
            new ModListSaveReporter(_dialogs, NullLogger<ModListSaveReporter>.Instance),
            NullLogger<ModListSwitchWorkflow>.Instance);

    [Test]
    public async Task BeforeTheFirstSave_TheCurrentNameIsDefault_AndNothingCanBeChanged()
    {
        _session.Current.Returns((string?)null);
        _session.CurrentName.Returns("Default");
        _session.CurrentList.Returns((ModList?)null);
        var workflow = Workflow();

        await Assert.That(workflow.CurrentName).IsEqualTo("Default");
        await Assert.That(workflow.HasCurrentList).IsFalse();
        await Assert.That(workflow.CanChangeCurrentList).IsFalse();
    }

    [Test]
    public async Task Default_CanBeCopied_ButNotRenamedOrDeleted()
    {
        _session.Current.Returns("Default");
        _session.CurrentName.Returns("Default");
        _session.CurrentList.Returns(Default);
        var workflow = Workflow();

        await Assert.That(workflow.HasCurrentList).IsTrue();
        await Assert.That(workflow.CanChangeCurrentList).IsFalse();
    }

    [Test]
    public async Task AnotherList_CanBeRenamedAndDeleted()
    {
        _session.Current.Returns("Mine");
        _session.CurrentName.Returns("Mine");
        _session.CurrentList.Returns(Mine);

        await Assert.That(Workflow().CanChangeCurrentList).IsTrue();
    }

    [Test]
    public async Task Loading_StagesTheList_MakesItCurrent_AndAppliesItThroughTheSync()
    {
        _session.Current.Returns("Default");
        _session.CurrentName.Returns("Default");
        _session.CurrentList.Returns(Default);

        await Workflow().LoadAsync("Mine");

        await _commands.Received(1).StageActiveOrderAsync(Arg.Is<IReadOnlyList<string>>(names => names.Count == 1 && names[0] == "A"));
        await _session.Received(1).SetCurrentAsync("Mine", Arg.Any<CancellationToken>());
        await _sync.Received(1).ApplyLoadedListAsync(Mine);
        await _offer.Received(1).OfferAsync(Mine, Arg.Any<IReadOnlyList<InstalledMod>>());
    }

    [Test]
    public async Task Loading_WithChangesNotApplied_AndCancel_ChangesNothing()
    {
        _session.Current.Returns("Default");
        _session.CurrentName.Returns("Default");
        _session.CurrentList.Returns(Default);
        _library.HasChanges.Returns(true);
        _library.ChangeCount.Returns(2);
        _dialogs.Answer(ListSwitchChoice.Cancel);

        await Workflow().LoadAsync("Mine");

        await Assert.That(_dialogs.Shown.Single().Title).IsEqualTo("Apply your changes first?");
        await _commands.DidNotReceive().StageActiveOrderAsync(Arg.Any<IReadOnlyList<string>>());
        await _sync.DidNotReceive().ApplyLoadedListAsync(Arg.Any<ModList>());
    }

    [Test]
    public async Task LoadingAListThatIsGone_DoesNothing()
    {
        await Workflow().LoadAsync("Gone");

        await _commands.DidNotReceive().StageActiveOrderAsync(Arg.Any<IReadOnlyList<string>>());
        await Assert.That(_dialogs.Shown).IsEmpty();
    }
}