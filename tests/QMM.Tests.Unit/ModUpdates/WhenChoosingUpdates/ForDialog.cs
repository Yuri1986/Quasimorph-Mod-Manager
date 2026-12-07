using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using QMM.App.Library.Services;
using QMM.App.ModUpdates.Services;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.Shell.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Shell.Exceptions;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenChoosingUpdates;

public class ForDialog
{
    private static readonly DateTimeOffset Updated = new(2025, 6, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo PlusTwo = TimeZoneInfo.CreateCustomTimeZone("QMM+2", TimeSpan.FromHours(2), "QMM+2", "QMM+2");

    private readonly LibraryFixture _fixture = new();
    private readonly RecordingDialogService _dialogs = new();
    private readonly RecordingShellLauncher _shell = new();
    private readonly LocalTimeFormatter _formatter;
    private readonly DialogModUpdatePrompt _prompt;

    public ForDialog()
    {
        var time = new FakeTimeProvider();
        time.SetLocalTimeZone(PlusTwo);
        _formatter = new LocalTimeFormatter(time);
        _prompt = new DialogModUpdatePrompt(_dialogs, new ModLabelFormatter(new ModSourceDetector()), _formatter, new PageOpener(_shell, _dialogs, NullLogger<PageOpener>.Instance));
    }

    private ModUpdateCandidate Candidate(ulong id) => new(
        _fixture.Mod($"{id} Mod", $"Mod{id}", new WorkshopModSource(id)),
        $"Mod {id}",
        new RemoteModVersion(
            RemoteModVersionKind.Available,
            Updated,
            ChangeNotesUrl: new Uri($"https://steamcommunity.com/sharedfiles/filedetails/changelog/{id}")));

    [Test]
    public async Task EveryModStartsTicked_WithItsSourceAndDates()
    {
        _dialogs.AnswerDialog<ModUpdatesDialogViewModel>(viewModel => null);

        _ = await _prompt.ChooseAsync([Candidate(1000001), Candidate(1000002)]);

        var viewModel = (ModUpdatesDialogViewModel)_dialogs.Shown.Single().ViewModel!;
        await Assert.That(viewModel.Items.All(item => item.IsSelected)).IsTrue();
        await Assert.That(viewModel.Items[0].Title).IsEqualTo("Mod 1000001");
        await Assert.That(viewModel.Items[0].Source).IsEqualTo("Workshop 1000001");
        await Assert.That(viewModel.Items[0].InstalledText).IsEqualTo("unknown");
        await Assert.That(viewModel.Items[0].UpdatedText).IsEqualTo("2025-06-01 02:00");
    }

    [Test]
    public async Task UpdateSelected_ReturnsTheTickedMods()
    {
        var first = Candidate(1000001);
        _dialogs.AnswerDialog<ModUpdatesDialogViewModel>(viewModel =>
        {
            viewModel.Items[1].IsSelected = false;
            viewModel.UpdateSelectedCommand.Execute(null);
            return viewModel.Result;
        });

        var chosen = await _prompt.ChooseAsync([first, Candidate(1000002)]);

        await Assert.That(chosen).IsEquivalentTo([first]);
    }

    [Test]
    public async Task UpdateSelected_NeedsATickedMod()
    {
        var items = new[] { new ModUpdateItemViewModel(Candidate(1000001), "Workshop 1000001", _formatter, 0, _ => Task.CompletedTask) };
        var viewModel = new ModUpdatesDialogViewModel(items);

        items[0].IsSelected = false;

        await Assert.That(viewModel.UpdateSelectedCommand.CanExecute(null)).IsFalse();
        await Assert.That(viewModel.UpdateAllCommand.CanExecute(null)).IsTrue();
    }

    [Test]
    public async Task UpdateAll_ReturnsEveryMod_TickedOrNot()
    {
        _dialogs.AnswerDialog<ModUpdatesDialogViewModel>(viewModel =>
        {
            viewModel.Items[0].IsSelected = false;
            viewModel.UpdateAllCommand.Execute(null);
            return viewModel.Result;
        });

        var chosen = await _prompt.ChooseAsync([Candidate(1000001), Candidate(1000002)]);

        await Assert.That(chosen.Count).IsEqualTo(2);
    }

    [Test]
    public async Task NotNow_ReturnsNothing()
    {
        _dialogs.AnswerDialog<ModUpdatesDialogViewModel>(viewModel =>
        {
            viewModel.NotNowCommand.Execute(null);
            return viewModel.Result;
        });

        var chosen = await _prompt.ChooseAsync([Candidate(1000001)]);

        await Assert.That(chosen).IsEmpty();
    }

    [Test]
    public async Task TheChangeNotesLink_OpensInTheBrowser()
    {
        _dialogs.AnswerDialog<ModUpdatesDialogViewModel>(viewModel =>
        {
            viewModel.Items[0].OpenChangeNotesCommand.Execute(null);
            return null;
        });

        _ = await _prompt.ChooseAsync([Candidate(1000001)]);

        await Assert.That(_shell.Opened).IsEquivalentTo(["https://steamcommunity.com/sharedfiles/filedetails/changelog/1000001"]);
    }

    [Test]
    public async Task AChangeNotesLinkThatFails_ShowsTheSameErrorAsBefore()
    {
        _shell.Failure = new ShellLaunchException("No browser.");
        _dialogs.AnswerDialog<ModUpdatesDialogViewModel>(viewModel =>
        {
            viewModel.Items[0].OpenChangeNotesCommand.Execute(null);
            return null;
        });

        _ = await _prompt.ChooseAsync([Candidate(1000001)]);

        var error = _dialogs.Shown[1];
        await Assert.That(error.Title).IsEqualTo("Can't open the page");
        await Assert.That(error.Message).IsEqualTo("No browser.");
        await Assert.That(error.Buttons).IsEquivalentTo(["Close"]);
    }
}