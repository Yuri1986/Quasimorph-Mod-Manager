using QMM.App.Queue.ViewModels;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.Workshop.Services;

namespace QMM.Tests.Unit.Queue.WhenUsingAddByIdDialog;

public class ForTypedText
{
    private readonly AddByIdViewModel _dialog = new(new ModInputClassifier(new WorkshopUrls(new QueryStringReader()), new GitHubUrls()));

    [Test]
    public async Task AddIsUnavailable_UntilALineCanBeAdded()
    {
        await Assert.That(_dialog.AddCommand.CanExecute(null)).IsFalse();
        await Assert.That(_dialog.AddAndDownloadCommand.CanExecute(null)).IsFalse();

        _dialog.Text = "not an id";
        await Assert.That(_dialog.AddCommand.CanExecute(null)).IsFalse();

        _dialog.Text = "not an id\n3348894966";
        await Assert.That(_dialog.AddCommand.CanExecute(null)).IsTrue();
        await Assert.That(_dialog.AddAndDownloadCommand.CanExecute(null)).IsTrue();
        await Assert.That(_dialog.UsableCount).IsEqualTo(1);
    }

    [Test]
    public async Task EveryLine_IsPreviewedAsItWasRead()
    {
        _dialog.Text = "nope\nhttps://github.com/owner/repo\nhttps://steamcommunity.com/sharedfiles/filedetails/?id=3348894966";

        await Assert.That(_dialog.Lines.Select(line => (line.Label, line.Note))).IsEquivalentTo(
        [
            ("nope", $"Skipped: {ModInputClassifier.UnknownReason}"),
            ("owner/repo", AddByIdViewModel.GitHubNote),
            ("Workshop 3348894966", AddByIdViewModel.WorkshopNote),
        ]);
        await Assert.That(_dialog.Summary).IsEqualTo("2 of 3 lines can be added, 1 skipped.");
    }

    [Test]
    public async Task EmptyText_HasNoSummary()
    {
        _dialog.Text = "3348894966";
        _dialog.Text = string.Empty;

        await Assert.That(_dialog.Lines).IsEmpty();
        await Assert.That(_dialog.Summary).IsEmpty();
    }

    [Test]
    public async Task Add_ClosesWithEveryClassifiedLine()
    {
        var closed = false;
        _dialog.CloseRequested += (_, _) => closed = true;
        _dialog.Text = "3348894966\nnope";

        _dialog.AddCommand.Execute(null);

        await Assert.That(closed).IsTrue();
        await Assert.That(_dialog.DownloadNow).IsFalse();
        await Assert.That(_dialog.Result!.Select(input => input.Kind)).IsEquivalentTo([ModInputKind.Workshop, ModInputKind.Rejected]);
    }

    [Test]
    public async Task AddAndDownload_ClosesAndAsksToDownload()
    {
        _dialog.Text = "3348894966";

        _dialog.AddAndDownloadCommand.Execute(null);

        await Assert.That(_dialog.DownloadNow).IsTrue();
        await Assert.That(_dialog.Result!.Count).IsEqualTo(1);
    }

    [Test]
    public async Task Cancel_ClosesWithoutAResult()
    {
        _dialog.Text = "3348894966";

        _dialog.CancelCommand.Execute(null);

        await Assert.That(_dialog.Result).IsNull();
    }
}