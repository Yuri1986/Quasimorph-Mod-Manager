using QMM.App.Queue.ViewModels;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;

namespace QMM.Tests.Unit.Queue.WhenUsingAddByIdDialog;

public class ForTypedText
{
    private readonly AddByIdViewModel _dialog = new(new ModInputClassifier());

    [Test]
    public async Task AddIsUnavailable_UntilALineCanBeAdded()
    {
        await Assert.That(_dialog.AddCommand.CanExecute(null)).IsFalse();

        _dialog.Text = "not an id";
        await Assert.That(_dialog.AddCommand.CanExecute(null)).IsFalse();

        _dialog.Text = "not an id\n3348894966";
        await Assert.That(_dialog.AddCommand.CanExecute(null)).IsTrue();
        await Assert.That(_dialog.UsableCount).IsEqualTo(1);
    }

    [Test]
    public async Task UnusableLines_AreListedWithTheirReasons()
    {
        _dialog.Text = "nope, https://github.com/owner/repo, 3348894966";

        await Assert.That(_dialog.HasRejections).IsTrue();
        await Assert.That(_dialog.Rejections).IsEquivalentTo(
        [
            $"nope: {ModInputClassifier.UnknownReason}",
            $"https://github.com/owner/repo: {ModInputClassifier.GitHubNotYetReason}",
        ]);
    }

    [Test]
    public async Task Add_ClosesWithEveryClassifiedLine()
    {
        var closed = false;
        _dialog.CloseRequested += (_, _) => closed = true;
        _dialog.Text = "3348894966\nnope";

        _dialog.AddCommand.Execute(null);

        await Assert.That(closed).IsTrue();
        await Assert.That(_dialog.Result!.Select(input => input.Kind)).IsEquivalentTo([ModInputKind.Workshop, ModInputKind.Rejected]);
    }

    [Test]
    public async Task Cancel_ClosesWithoutAResult()
    {
        _dialog.Text = "3348894966";

        _dialog.CancelCommand.Execute(null);

        await Assert.That(_dialog.Result).IsNull();
    }
}